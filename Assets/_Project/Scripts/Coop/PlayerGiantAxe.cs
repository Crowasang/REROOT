using System;
using System.Collections.Generic;
using R3;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

// 길을 여는 도끼(우클릭). 씨앗 강화로 열리면 거대한 도끼가 앞을 한 번 내리찍어 길 안의 나무를 유물까지 모두 쓰러뜨린다.
// 판정은 서버만 한다. 도끼가 땅에 박히는 순간부터 가까운 나무 순서로, 틱마다 상한만큼만 친다(CleansingWaveQueue).
// 풀에서 다시 꺼내 쓰므로 입력은 CoopPlayer가 스폰마다 Bind/Unbind 한다.
[RequireComponent(typeof(CoopPlayer))]
public class PlayerGiantAxe : NetworkBehaviour, ICooldownSkill
{
    [Tooltip("보는 방향(눈)")]
    [SerializeField] private Transform _eye;

    private readonly NetworkVariable<bool> _isUnlocked = new();
    private readonly NetworkVariable<double> _readyAt = new();
    private readonly ReactiveProperty<bool> _isUnlockedView = new(false);
    private readonly ReactiveProperty<double> _readyAtView = new(0d);
    private readonly Subject<Unit> _onBagFull = new();
    private readonly Cooldown _cooldown = new();
    private readonly CleansingWaveQueue _queue = new();
    private readonly List<int> _trees = new();

    private CoopPlayer _player;
    private IStatService _stats;
    private IForest _forest;
    private ICoopRun _run;
    private ServerHitDealer _hitDealer;
    private SkillEffects _effects;
    private GiantAxeSettings _settings;
    private IDisposable _statsSubscription;
    private InputAction _axeAction;
    // 틱을 받는 중이면 그 틱 시스템. 접속이 닫히며 NetworkManager가 먼저 비어도 해제할 수 있게 들고 있는다.
    private NetworkTickSystem _tickSystem;
    private double _impactAt;
    private float _length;

    public ReadOnlyReactiveProperty<bool> IsUnlockedView => _isUnlockedView;
    public ReadOnlyReactiveProperty<double> ReadyAtView => _readyAtView;

    /// <summary>내 화면용. 가방이 가득 차서 못 썼다(HUD가 안내를 띄운다).</summary>
    public Observable<Unit> OnBagFull => _onBagFull;

    private void Awake()
    {
        _player = GetComponent<CoopPlayer>();
    }

    [Inject]
    public void Construct(IStatService _stats, IForest _forest, ICoopRun _run, ServerHitDealer _hitDealer, SkillEffects _effects,
        GiantAxeSettings _settings)
    {
        this._stats = _stats;
        this._forest = _forest;
        this._run = _run;
        this._hitDealer = _hitDealer;
        this._effects = _effects;
        this._settings = _settings;
    }

    public override void OnNetworkSpawn()
    {
        _isUnlocked.OnValueChanged += HandleUnlockedChanged;
        _readyAt.OnValueChanged += HandleReadyAtChanged;

        if (IsServer)
        {
            // 풀에서 다시 꺼낸 플레이어도 바로 쓸 수 있게 시작한다.
            _cooldown.Start(0d, 0f);
            _readyAt.Value = 0d;
            WriteUnlocked();
            _statsSubscription?.Dispose();
            _statsSubscription = _stats.OnChanged.Subscribe(_ => WriteUnlocked());
        }

        _isUnlockedView.Value = _isUnlocked.Value;
        _readyAtView.Value = _readyAt.Value;
    }

    public override void OnNetworkDespawn()
    {
        _isUnlocked.OnValueChanged -= HandleUnlockedChanged;
        _readyAt.OnValueChanged -= HandleReadyAtChanged;
        _statsSubscription?.Dispose();
        _statsSubscription = null;
        StopFelling();
        Unbind();
    }

    public override void OnDestroy()
    {
        Unbind();
        StopFelling();
        _statsSubscription?.Dispose();
        _isUnlockedView.Dispose();
        _readyAtView.Dispose();
        _onBagFull.Dispose();
        base.OnDestroy();
    }

    /// <summary>내 플레이어일 때 GiantAxe 액션을 받기 시작한다.</summary>
    public void Bind(InputAction _axeAction)
    {
        Unbind();
        this._axeAction = _axeAction;
        _axeAction.performed += HandleAxe;
    }

    public void Unbind()
    {
        if (_axeAction == null)
        {
            return;
        }

        _axeAction.performed -= HandleAxe;
        _axeAction = null;
    }

    // 커서가 잠겨 있을 때(메뉴가 닫혀 있을 때)만 보낸다. 쓸 수 있는지는 서버가 다시 검사한다.
    private void HandleAxe(InputAction.CallbackContext _context)
    {
        if (Cursor.lockState != CursorLockMode.Locked || !_isUnlocked.Value)
        {
            return;
        }

        if (!_player.IsInPlainZone && _player.Backpack.IsFull)
        {
            _onBagFull.OnNext(Unit.Default);
            return;
        }

        SlamServerRpc(_eye.forward);
    }

    [Rpc(SendTo.Server)]
    private void SlamServerRpc(Vector3 _forward, RpcParams _rpcParams = default)
    {
        double _now = NetworkManager.ServerTime.Time;
        if (_rpcParams.Receive.SenderClientId != OwnerClientId
            || !GiantAxeRules.CanCast(_isUnlocked.Value, _cooldown.IsReady(_now), _run.State.CurrentValue, _player.IsInPlainZone, _player.Backpack.IsFull)
            || !GiantAxeLane.TryCreate(transform.position, _forward, _stats.Evaluate(StatType.GiantAxeLength, 0f),
                _stats.Evaluate(StatType.GiantAxeWidth, _settings.BaseWidth), out GiantAxeLane _lane))
        {
            return;
        }

        _forest.QueryStanding(_lane.Middle, _lane.QueryRadius, _trees);
        _trees.RemoveAll(_index => !_lane.Contains(_forest.PlacementOf(_index).Position, _forest.TrunkRadiusOf(_index)));
        _queue.Begin(_trees, _index => _lane.Along(_forest.PlacementOf(_index).Position));
        _length = _lane.Length;
        _impactAt = _now + _settings.ImpactSeconds;
        _cooldown.Start(_now, _settings.CooldownSeconds);
        _readyAt.Value = _now + _cooldown.Remaining(_now);
        _effects.PlayGiantAxe(_lane);
        if (_tickSystem == null)
        {
            _tickSystem = NetworkManager.NetworkTickSystem;
            _tickSystem.Tick += HandleTick;
        }
    }

    // 서버 전용. 도끼가 박힌 뒤부터 갈라짐이 지나간 나무를 친다. 그사이 남이 먼저 쓰러뜨린 나무는 건너뛴다.
    private void HandleTick()
    {
        float _elapsed = (float)(NetworkManager.ServerTime.Time - _impactAt);
        if (_elapsed < 0f)
        {
            return;
        }

        _queue.Take(_elapsed, _length, _settings.ShockSeconds, _settings.MaxFellsPerTick, _trees);
        foreach (int _index in _trees)
        {
            if (_forest.IsStanding(_index))
            {
                _hitDealer.DealTree(OwnerClientId, _index, _forest.MaxHpOf(_index), 0f, 1f);
            }
        }

        if (_queue.IsDone)
        {
            StopFelling();
        }
    }

    private void StopFelling()
    {
        _queue.Clear();
        if (_tickSystem != null)
        {
            _tickSystem.Tick -= HandleTick;
            _tickSystem = null;
        }
    }

    private void WriteUnlocked()
    {
        _isUnlocked.Value = _stats.Evaluate(StatType.GiantAxeLength, 0f) > 0f;
    }

    private void HandleUnlockedChanged(bool _previous, bool _current)
    {
        _isUnlockedView.Value = _current;
    }

    private void HandleReadyAtChanged(double _previous, double _current)
    {
        _readyAtView.Value = _current;
    }
}
