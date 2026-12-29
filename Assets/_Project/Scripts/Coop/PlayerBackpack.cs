using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 플레이어 프리팹에 붙는 개인 가방. 담기·꺼내기는 서버만 하고, 개수는 NetworkVariable로 모두에게 보인다.
// 용량은 팀 강화(IStatService의 BackpackCapacity)를 따른다. 강화가 바뀌면 서버가 바로 다시 정한다.
// 가방이 줄면 서버가 플레이어 몸에 닿은 조각을 다시 줍는다(가득 차서 못 주운 조각이 발밑에 남아 있을 수 있으므로).
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerBackpack : NetworkBehaviour
{
    [Tooltip("목재 조각이 있는 레이어. 재줍기 검색이 이 레이어만 본다.")]
    [SerializeField] private LayerMask _chunkLayers;

    private readonly NetworkVariable<int> _count = new();
    private readonly NetworkVariable<int> _capacity = new();
    private readonly ReactiveProperty<int> _countView = new(0);
    private readonly ReactiveProperty<int> _capacityView = new(0);
    private Collider[] _overlapBuffer;

    private IWoodChunkSpawner _spawner;
    private CoopSettings _settings;
    private CapsuleCollider _capsule;
    private Backpack _backpack;
    private IStatService _stats;
    private IDisposable _statsSubscription;

    /// <summary>들어 있는 목재 양(서버만 쓴다)</summary>
    public NetworkVariable<int> Count => _count;

    /// <summary>담을 수 있는 목재 양(서버만 쓴다)</summary>
    public NetworkVariable<int> Capacity => _capacity;

    /// <summary>HUD용. NetworkVariable 값이 바뀔 때마다 갱신된다.</summary>
    public ReadOnlyReactiveProperty<int> CountView => _countView;

    public ReadOnlyReactiveProperty<int> CapacityView => _capacityView;

    private void Awake()
    {
        _capsule = GetComponent<CapsuleCollider>();
    }

    [Inject]
    public void Construct(IWoodChunkSpawner _spawner, CoopSettings _settings, IStatService _stats)
    {
        this._spawner = _spawner;
        this._settings = _settings;
        this._stats = _stats;
        // 조각마다 콜라이더가 둘(실체, 트리거)이라 바닥 한도의 2배면 더미가 아무리 커도 잘리지 않는다.
        _overlapBuffer = new Collider[_settings.FloorChunkLimit * 2];
    }

    public override void OnNetworkSpawn()
    {
        _count.OnValueChanged += HandleCountChanged;
        _capacity.OnValueChanged += HandleCapacityChanged;

        if (IsServer)
        {
            // 풀에서 다시 꺼낸 플레이어도 빈 가방으로 시작한다.
            _backpack = new Backpack(EvaluateCapacity());
            _count.Value = 0;
            _capacity.Value = _backpack.Capacity;
            _statsSubscription?.Dispose();
            _statsSubscription = _stats.OnChanged.Subscribe(_ => ApplyCapacity());
        }

        _countView.Value = _count.Value;
        _capacityView.Value = _capacity.Value;
    }

    public override void OnNetworkDespawn()
    {
        _count.OnValueChanged -= HandleCountChanged;
        _capacity.OnValueChanged -= HandleCapacityChanged;
        _statsSubscription?.Dispose();
        _statsSubscription = null;

        // 나간 사람의 가방은 그 자리에 떨군다. NGO는 OnClientDisconnectCallback보다 먼저 플레이어를 디스폰하므로
        // 그 콜백에서는 이 가방을 이미 찾을 수 없다. 그래서 디스폰 때(= 나갈 때) 비운다.
        // 디스폰 도중에 새로 스폰하지 않도록 다음 프레임에 떨군다.
        if (IsServer && _backpack != null && NetworkManager != null && !NetworkManager.ShutdownInProgress)
        {
            int _wood = _backpack.TakeAll();
            if (_wood > 0)
            {
                DropLaterAsync(_wood, transform.position, destroyCancellationToken).Forget();
            }
        }
    }

    public override void OnDestroy()
    {
        _statsSubscription?.Dispose();
        _countView.Dispose();
        _capacityView.Dispose();
        base.OnDestroy();
    }

    /// <summary>서버 전용. 조각의 양을 담을 수 있는 만큼 담고 남은 양은 조각에 남긴다.</summary>
    public void ServerTryPickUp(WoodChunk _chunk)
    {
        if (!IsServer || _backpack == null || _chunk == null || !_chunk.IsSpawned)
        {
            return;
        }

        int _taken = _backpack.TryAdd(_chunk.Amount.Value);
        if (_taken <= 0)
        {
            return;
        }

        _count.Value = _backpack.Count;
        _chunk.ServerConsume(_taken);
    }

    /// <summary>서버 전용. 담을 수 있는 만큼 담고 실제로 담은 양을 돌려준다(벤 나무의 목재가 바로 들어온다).</summary>
    public int ServerAdd(int _amount)
    {
        if (!IsServer || _backpack == null)
        {
            return 0;
        }

        int _added = _backpack.TryAdd(_amount);
        _count.Value = _backpack.Count;
        return _added;
    }

    /// <summary>서버 전용. 용량을 넘어도 전부 담는다(쓰러뜨린 나무의 목재). 가득 찬 동안은 유물 나무만 벨 수 있다.</summary>
    public int ServerAddAll(int _amount)
    {
        if (!IsServer || _backpack == null)
        {
            return 0;
        }

        int _added = _backpack.AddAll(_amount);
        _count.Value = _backpack.Count;
        return _added;
    }

    /// <summary>가방이 가득 찼는지(모든 화면). 가득 차면 유물 나무만 벨 수 있다(FullBagTargets).</summary>
    public bool IsFull => _countView.CurrentValue >= _capacityView.CurrentValue;

    /// <summary>서버 전용. 전부 꺼내고 꺼낸 양을 돌려준다(분쇄기용). 비워진 만큼 발밑 조각을 다시 줍는다.</summary>
    public int ServerTakeAll()
    {
        if (!IsServer || _backpack == null)
        {
            return 0;
        }

        int _taken = _backpack.TakeAll();
        AfterShrink();
        return _taken;
    }

    /// <summary>서버 전용. 최대 _amount만큼 꺼내고 실제로 꺼낸 양을 돌려준다.</summary>
    public int ServerTake(int _amount)
    {
        if (!IsServer || _backpack == null)
        {
            return 0;
        }

        int _taken = _backpack.Take(_amount);
        AfterShrink();
        return _taken;
    }

    /// <summary>서버 전용. 가방을 전부 비워 _position에 조각으로 떨군다.</summary>
    public void ServerDropAll(Vector3 _position)
    {
        if (!IsServer || _backpack == null)
        {
            return;
        }

        int _wood = _backpack.TakeAll();
        _count.Value = _backpack.Count;
        _spawner.ServerSpawnWood(_wood, _position);
    }

    private int EvaluateCapacity()
    {
        return Mathf.Max(1, Mathf.RoundToInt(_stats.Evaluate(StatType.BackpackCapacity, _settings.BackpackCapacity)));
    }

    // 용량이 늘면 발밑에 남아 있던 조각을 바로 줍는다(가득 차서 못 주운 조각).
    private void ApplyCapacity()
    {
        if (_backpack == null)
        {
            return;
        }

        int _newCapacity = EvaluateCapacity();
        if (_newCapacity == _backpack.Capacity)
        {
            return;
        }

        _backpack.SetCapacity(_newCapacity);
        _capacity.Value = _newCapacity;
        PickUpNearby();
    }

    private void AfterShrink()
    {
        if (_count.Value == _backpack.Count)
        {
            return;
        }

        _count.Value = _backpack.Count;
        PickUpNearby();
    }

    // 플레이어 몸(캡슐)에 닿은 조각 트리거를 찾아 다시 줍는다. 조각의 OnTriggerEnter와 같은 조건이다.
    private void PickUpNearby()
    {
        Vector3 _center = transform.TransformPoint(_capsule.center);
        float _half = Mathf.Max(0f, _capsule.height * 0.5f - _capsule.radius);
        Vector3 _up = Vector3.up * _half;
        int _hits = Physics.OverlapCapsuleNonAlloc(_center + _up, _center - _up, _capsule.radius, _overlapBuffer, _chunkLayers, QueryTriggerInteraction.Collide);
        for (int i = 0; i < _hits && !_backpack.IsFull; i++)
        {
            if (_overlapBuffer[i].TryGetComponent(out WoodChunk _chunk))
            {
                ServerTryPickUp(_chunk);
            }
        }
    }

    private async UniTaskVoid DropLaterAsync(int _wood, Vector3 _position, CancellationToken _token)
    {
        await UniTask.NextFrame(_token);
        _spawner.ServerSpawnWood(_wood, _position);
    }

    private void HandleCountChanged(int _previous, int _current)
    {
        _countView.Value = _current;
    }

    private void HandleCapacityChanged(int _previous, int _current)
    {
        _capacityView.Value = _current;
    }
}
