using System.Collections.Generic;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 가운데 분쇄기(씬 NetworkBehaviour). 넣기와 갈기가 나뉜다.
// 넣기: 범위 안에서 E를 누르고 있는 사람의 가방 목재를 서버가 투입구(GrinderHopper)에 옮긴다(FeedSpeed, 꽉 차면 가방에 남는다).
// 갈기: 분쇄기가 투입구의 목재를 혼자 조금씩 갈아 팀 돈(협동 팀 지갑 IWallet.Wood)으로 바꾼다(GrindSpeed·MoneyPerWood).
// 투입구 용량은 HopperCapacity 강화를 따른다. 드론·순간이동은 ServerAdd로, REROOT는 ServerClear로 쓴다.
// 범위는 SphereCollider 트리거다. 서버는 들어온 플레이어를 모으고, 내 화면은 내 플레이어가 들어 있는지만 HUD 안내용으로 알린다.
// 안에 든 양(_stored)·용량(_capacity)·갈리는 중(_isGrinding)·넣는 중(_isFeeding)은 모든 화면이 본다(앞면 숫자·더미·연출).
[RequireComponent(typeof(SphereCollider))]
public class GrinderMachine : NetworkBehaviour, IGrindZone
{
    // 던지는 통나무가 나오는 자리(플레이어 발밑 기준, 연출용)
    private const float FEED_HAND_HEIGHT = 1.2f;
    private const float FEED_HAND_FORWARD = 0.4f;

    [Tooltip("드론이 목재를 내려놓는 위치(투입구 위). 비우면 분쇄기 위치를 쓴다.")]
    [SerializeField] private Transform _dropPoint;
    [Tooltip("넣는 통나무가 날아가는 연출(모든 화면)")]
    [SerializeField] private GrinderFeedView _feedView;

    private readonly NetworkVariable<bool> _isGrinding = new();
    private readonly NetworkVariable<bool> _isFeeding = new();
    private readonly NetworkVariable<int> _stored = new();
    private readonly NetworkVariable<int> _capacity = new();
    private readonly ReactiveProperty<bool> _isGrindingView = new(false);
    private readonly ReactiveProperty<bool> _isFeedingView = new(false);
    private readonly ReactiveProperty<int> _storedView = new(0);
    private readonly ReactiveProperty<int> _capacityView = new(0);
    private readonly ReactiveProperty<bool> _isLocalPlayerInRange = new(false);
    private readonly List<CoopPlayer> _playersInRange = new();
    private readonly Dictionary<CoopPlayer, Grinder> _feeders = new();
    private readonly List<CoopPlayer> _staleBuffer = new();

    private CoopSettings _settings;
    private IWallet _wallet;
    private IStatService _stats;
    private NetworkTickSystem _tickSystem;
    private GrinderHopper _hopper;
    // E로 넣어 투입구로 날아가는 중인 목재. 도착해야 투입구에 들어가고, 날아가는 동안에도 자리는 맡아 둔다.
    private GrinderFeedQueue _feedQueue;
    private Grinder _machineGrinder;

    /// <summary>모든 화면용. 분쇄기가 지금 안에 든 목재를 갈고 있으면 true(연출용)</summary>
    public ReadOnlyReactiveProperty<bool> IsGrindingView => _isGrindingView;

    /// <summary>모든 화면용. 누군가 지금 목재를 넣고 있으면 true(연출용)</summary>
    public ReadOnlyReactiveProperty<bool> IsFeedingView => _isFeedingView;

    public ReadOnlyReactiveProperty<bool> IsLocalPlayerInRange => _isLocalPlayerInRange;
    public ReadOnlyReactiveProperty<int> StoredView => _storedView;
    public ReadOnlyReactiveProperty<int> CapacityView => _capacityView;
    public Vector3 DropPoint => _dropPoint != null ? _dropPoint.position : transform.position;
    public int ServerFreeSpace => _hopper == null ? 0 : Mathf.Max(0, _hopper.FreeSpace - _feedQueue.Pending);

    [Inject]
    public void Construct(CoopSettings _settings, IWallet _wallet, IStatService _stats, ILocalPlayer _localPlayer)
    {
        this._settings = _settings;
        this._wallet = _wallet;
        this._stats = _stats;
        GetComponent<SphereCollider>().radius = _settings.GrindRange;

        // 내 플레이어가 사라지면(나감, 연결 끊김) 트리거 나가기 이벤트가 안 올 수 있으므로 안내를 직접 끈다.
        _localPlayer.Player.Where(_player => _player == null).Subscribe(_ => _isLocalPlayerInRange.Value = false).AddTo(this);
    }

    public override void OnNetworkSpawn()
    {
        _isGrinding.OnValueChanged += HandleGrindingChanged;
        _isFeeding.OnValueChanged += HandleFeedingChanged;
        _stored.OnValueChanged += HandleStoredChanged;
        _capacity.OnValueChanged += HandleCapacityChanged;

        if (IsServer)
        {
            _hopper = new GrinderHopper(EvaluateCapacity());
            _feedQueue = new GrinderFeedQueue();
            _machineGrinder = new Grinder(EvaluateGrindSpeed());
            _capacity.Value = _hopper.Capacity;
            _stored.Value = 0;
            _tickSystem = NetworkManager.NetworkTickSystem;
            _tickSystem.Tick += HandleTick;
        }

        _isGrindingView.Value = _isGrinding.Value;
        _isFeedingView.Value = _isFeeding.Value;
        _storedView.Value = _stored.Value;
        _capacityView.Value = _capacity.Value;
    }

    public override void OnNetworkDespawn()
    {
        _isGrinding.OnValueChanged -= HandleGrindingChanged;
        _isFeeding.OnValueChanged -= HandleFeedingChanged;
        _stored.OnValueChanged -= HandleStoredChanged;
        _capacity.OnValueChanged -= HandleCapacityChanged;
        if (_tickSystem != null)
        {
            _tickSystem.Tick -= HandleTick;
            _tickSystem = null;
        }

        _playersInRange.Clear();
        _feeders.Clear();
        _hopper = null;
        _feedQueue = null;
        _machineGrinder = null;
        _isLocalPlayerInRange.Value = false;
        // 나가거나 종료할 때 갈던 중이었어도 로비 화면의 연출·숫자는 멈춘다.
        _isGrindingView.Value = false;
        _isFeedingView.Value = false;
        _storedView.Value = 0;
    }

    public override void OnDestroy()
    {
        _isGrindingView.Dispose();
        _isFeedingView.Dispose();
        _storedView.Dispose();
        _capacityView.Dispose();
        _isLocalPlayerInRange.Dispose();
        base.OnDestroy();
    }

    public int ServerAdd(int _amount)
    {
        if (!IsServer || _hopper == null)
        {
            return 0;
        }

        // 날아가는 중인 목재 자리를 빼고 받는다(도착했을 때 넘치지 않게).
        int _accepted = _hopper.Add(Mathf.Min(_amount, ServerFreeSpace));
        _stored.Value = _hopper.Stored;
        return _accepted;
    }

    public void ServerClear()
    {
        if (!IsServer || _hopper == null)
        {
            return;
        }

        _hopper.Clear();
        _feedQueue.Clear();
        _machineGrinder.Stop();
        _stored.Value = 0;
    }

    private void OnTriggerEnter(Collider _other)
    {
        CoopPlayer _player = _other.GetComponentInParent<CoopPlayer>();
        if (_player == null)
        {
            return;
        }

        if (IsServer && !_playersInRange.Contains(_player))
        {
            _playersInRange.Add(_player);
        }

        if (_player.IsSpawned && _player.IsOwner)
        {
            _isLocalPlayerInRange.Value = true;
        }
    }

    private void OnTriggerExit(Collider _other)
    {
        CoopPlayer _player = _other.GetComponentInParent<CoopPlayer>();
        if (_player == null)
        {
            return;
        }

        if (IsServer)
        {
            RemovePlayer(_player);
        }

        if (_player.IsOwner)
        {
            _isLocalPlayerInRange.Value = false;
        }
    }

    // 서버 틱마다: 용량 갱신 → 날아가던 목재 도착 → E를 누르는 사람의 가방에서 던져 넣기 → 투입구에서 갈아 팀 돈에 더하기.
    private void HandleTick()
    {
        float _delta = 1f / _tickSystem.TickRate;
        double _now = NetworkManager.ServerTime.Time;
        _hopper.SetCapacity(EvaluateCapacity());
        _capacity.Value = _hopper.Capacity;
        _hopper.Add(_feedQueue.TakeLanded(_now));

        _isFeeding.Value = FeedFromBackpacks(_delta, _now);
        _isGrinding.Value = GrindStored(_delta);
        _stored.Value = _hopper.Stored;
    }

    private bool FeedFromBackpacks(float _delta, double _now)
    {
        bool _anyFeeding = false;
        float _feedPerSecond = _stats.Evaluate(StatType.FeedSpeed, _settings.FeedWoodPerSecond);

        // 나간·풀로 돌아간 플레이어는 트리거 나가기가 안 올 수 있어 여기서 정리한다.
        _staleBuffer.Clear();
        foreach (CoopPlayer _player in _playersInRange)
        {
            if (_player == null || !_player.IsSpawned || !_player.gameObject.activeInHierarchy)
            {
                _staleBuffer.Add(_player);
            }
        }

        foreach (CoopPlayer _player in _staleBuffer)
        {
            RemovePlayer(_player);
        }

        foreach (CoopPlayer _player in _playersInRange)
        {
            if (!_feeders.TryGetValue(_player, out Grinder _feeder))
            {
                _feeder = new Grinder(_feedPerSecond);
                _feeders.Add(_player, _feeder);
            }

            _feeder.SetWoodPerSecond(_feedPerSecond);

            // 꽉 차면 넣을 수 있는 양이 0이라 가방에서 빼지 않는다(목재는 가방에 남는다).
            int _available = Mathf.Min(_player.Backpack.Count.Value, ServerFreeSpace);
            if (!_player.ServerWantsGrind || _available <= 0)
            {
                _feeder.Stop();
                continue;
            }

            _anyFeeding = true;
            int _amount = _feeder.Tick(_delta, _available);
            if (_amount <= 0)
            {
                continue;
            }

            // 가방에서는 바로 빼고, 투입구에는 통나무가 날아가 닿은 뒤에 들어간다.
            int _taken = _player.Backpack.ServerTake(_amount);
            if (_taken > 0)
            {
                _feedQueue.Enqueue(_taken, _now + _settings.FeedFlightSeconds);
                PlayFeedRpc(new NetworkObjectReference(_player.NetworkObject), _taken);
            }
        }

        return _anyFeeding;
    }

    private bool GrindStored(float _delta)
    {
        _machineGrinder.SetWoodPerSecond(EvaluateGrindSpeed());
        bool _hasWood = _hopper.Stored > 0;
        int _amount = _machineGrinder.Tick(_delta, _hopper.Stored);
        int _ground = _hopper.Take(_amount);
        if (_ground > 0)
        {
            int _moneyPerWood = Mathf.Max(0, Mathf.RoundToInt(_stats.Evaluate(StatType.MoneyPerWood, _settings.MoneyPerWood)));
            _wallet.AddWood(_ground * _moneyPerWood);
        }

        return _hasWood;
    }

    private int EvaluateCapacity()
    {
        return Mathf.Max(1, Mathf.RoundToInt(_stats.Evaluate(StatType.HopperCapacity, _settings.HopperCapacity)));
    }

    private float EvaluateGrindSpeed()
    {
        return _stats.Evaluate(StatType.GrindSpeed, _settings.GrindWoodPerSecond);
    }

    private void RemovePlayer(CoopPlayer _player)
    {
        _playersInRange.Remove(_player);
        if (_player != null && _feeders.TryGetValue(_player, out Grinder _feeder))
        {
            _feeder.Stop();
        }

        _feeders.Remove(_player);
    }

    // 모든 화면: 넣은 사람의 손 앞에서 투입구로 통나무를 던지는 연출.
    [Rpc(SendTo.Everyone)]
    private void PlayFeedRpc(NetworkObjectReference _playerReference, int _amount)
    {
        if (_feedView == null || _settings == null || !_playerReference.TryGet(out NetworkObject _player))
        {
            return;
        }

        Transform _body = _player.transform;
        Vector3 _from = _body.position + Vector3.up * FEED_HAND_HEIGHT + _body.forward * FEED_HAND_FORWARD;
        _feedView.Play(_from, _amount, _settings.FeedFlightSeconds);
    }

    private void HandleGrindingChanged(bool _previous, bool _current)
    {
        _isGrindingView.Value = _current;
    }

    private void HandleFeedingChanged(bool _previous, bool _current)
    {
        _isFeedingView.Value = _current;
    }

    private void HandleStoredChanged(int _previous, int _current)
    {
        _storedView.Value = _current;
    }

    private void HandleCapacityChanged(int _previous, int _current)
    {
        _capacityView.Value = _current;
    }
}
