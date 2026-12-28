using System.Collections.Generic;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 가운데 분쇄기(씬 NetworkBehaviour). 넣기와 갈기가 나뉜다.
// 넣기: 범위 안에서 E를 누르고 있는 사람의 가방 목재를 서버가 투입구(GrinderHopper)에 옮긴다(FeedSpeed, 투입구에 제한 없음).
// 갈기: 분쇄기가 투입구의 목재를 혼자 조금씩 갈아 팀 돈(협동 팀 지갑 IWallet.Wood)으로 바꾼다(GrindSpeed·MoneyPerWood, 행운 DoubleGoldChance면 그 몫이 두 배).
// 드론·순간이동은 ServerAdd로, 비우기는 ServerClear로 쓴다.
// 범위는 SphereCollider 트리거다. 서버는 들어온 플레이어를 모으고, 내 화면은 내 플레이어가 들어 있는지만 HUD 안내용으로 알린다.
// 안에 든 양(_stored)·갈리는 중(_isGrinding)·넣는 중(_isFeeding)은 모든 화면이 본다(앞면 숫자·더미·연출).
[RequireComponent(typeof(SphereCollider))]
public class GrinderMachine : NetworkBehaviour, IGrindZone
{
    // 넣기 연출 RPC를 한 사람당 이 간격(초)보다 자주 보내지 않는다(그 사이 넣은 양은 모아서 보낸다).
    private const double FEED_FX_INTERVAL = 0.12;

    [Tooltip("드론이 목재를 내려놓는 위치(투입구 위). 비우면 분쇄기 위치를 쓴다.")]
    [SerializeField] private Transform _dropPoint;
    [Tooltip("넣는 통나무가 날아가는 연출(모든 화면)")]
    [SerializeField] private GrinderFeedView _feedView;

    private readonly NetworkVariable<bool> _isGrinding = new();
    private readonly NetworkVariable<bool> _isFeeding = new();
    private readonly NetworkVariable<int> _stored = new();
    private readonly NetworkVariable<long> _fedTotal = new();
    private readonly ReactiveProperty<bool> _isGrindingView = new(false);
    private readonly ReactiveProperty<bool> _isFeedingView = new(false);
    private readonly ReactiveProperty<int> _storedView = new(0);
    private readonly ReactiveProperty<long> _fedTotalView = new(0);
    private readonly ReactiveProperty<bool> _isLocalPlayerInRange = new(false);
    private readonly List<CoopPlayer> _playersInRange = new();
    private readonly Dictionary<CoopPlayer, Grinder> _feeders = new();
    // 사람마다 아직 연출로 보내지 않은 넣은 양과 마지막으로 보낸 시각(서버 시간)
    // 넣기 연출 묶음. 키는 플레이어(CoopPlayer)나 일꾼(NetworkObject).
    private readonly Dictionary<UnityEngine.Object, (int pending, double sentAt)> _feedFx = new();
    private readonly List<CoopPlayer> _staleBuffer = new();

    private CoopSettings _settings;
    private IWallet _wallet;
    private IStatService _stats;
    private NetworkTickSystem _tickSystem;
    private GrinderHopper _hopper;
    private ICoopWorldStore _worldStore;
    // E로 넣어 투입구로 날아가는 중인 목재. 도착해야 투입구에 들어가고, 날아가는 동안에도 자리는 맡아 둔다.
    private GrinderFeedQueue _feedQueue;
    private Grinder _machineGrinder;
    private readonly GoldPayout _payout = new();

    /// <summary>모든 화면용. 분쇄기가 지금 안에 든 목재를 갈고 있으면 true(연출용)</summary>
    public ReadOnlyReactiveProperty<bool> IsGrindingView => _isGrindingView;

    /// <summary>모든 화면용. 누군가 지금 목재를 넣고 있으면 true(연출용)</summary>
    public ReadOnlyReactiveProperty<bool> IsFeedingView => _isFeedingView;

    public ReadOnlyReactiveProperty<bool> IsLocalPlayerInRange => _isLocalPlayerInRange;
    public ReadOnlyReactiveProperty<int> StoredView => _storedView;
    public ReadOnlyReactiveProperty<long> FedTotalView => _fedTotalView;
    public Vector3 DropPoint => _dropPoint != null ? _dropPoint.position : transform.position;
    // 투입구에 제한이 없으므로 서버가 돌고 있으면 늘 받을 수 있다.
    public int ServerFreeSpace => _hopper == null ? 0 : int.MaxValue;

    // 투입구로 날아가는 중인 목재도 넣은 것이므로 함께 저장한다(넣자마자 나가도 사라지지 않게).
    public int? ServerSavedStored => _hopper == null ? null : _hopper.Stored + _feedQueue.Pending;

    [Inject]
    public void Construct(CoopSettings _settings, IWallet _wallet, IStatService _stats, ILocalPlayer _localPlayer, ICoopWorldStore _worldStore)
    {
        this._settings = _settings;
        this._worldStore = _worldStore;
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
        _fedTotal.OnValueChanged += HandleFedTotalChanged;

        if (IsServer)
        {
            _hopper = new GrinderHopper();
            // 호스트 세이브에 남은 분쇄기 안 목재를 되살린다(처음부터면 0).
            _hopper.Restore(_worldStore?.Snapshot?.GrinderWood ?? 0);
            _feedQueue = new GrinderFeedQueue();
            _machineGrinder = new Grinder(EvaluateGrindSpeed());
            _stored.Value = _hopper.Stored;
            _tickSystem = NetworkManager.NetworkTickSystem;
            _tickSystem.Tick += HandleTick;
        }

        _isGrindingView.Value = _isGrinding.Value;
        _isFeedingView.Value = _isFeeding.Value;
        _storedView.Value = _stored.Value;
        _fedTotalView.Value = _fedTotal.Value;
    }

    public override void OnNetworkDespawn()
    {
        _isGrinding.OnValueChanged -= HandleGrindingChanged;
        _isFeeding.OnValueChanged -= HandleFeedingChanged;
        _stored.OnValueChanged -= HandleStoredChanged;
        _fedTotal.OnValueChanged -= HandleFedTotalChanged;
        if (_tickSystem != null)
        {
            _tickSystem.Tick -= HandleTick;
            _tickSystem = null;
        }

        _playersInRange.Clear();
        _feeders.Clear();
        _feedFx.Clear();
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
        _fedTotalView.Dispose();
        _isLocalPlayerInRange.Dispose();
        base.OnDestroy();
    }

    public int ServerAdd(int _amount)
    {
        if (!IsServer || _hopper == null)
        {
            return 0;
        }

        // 제한 없이 다 받는다.
        int _accepted = _hopper.Add(_amount);
        _stored.Value = _hopper.Stored;
        _fedTotal.Value = _hopper.TotalAdded;
        return _accepted;
    }

    public void ServerFeed(NetworkObject _source, int _amount)
    {
        if (!IsServer || _hopper == null || _source == null || _amount <= 0)
        {
            return;
        }

        double _now = NetworkManager.ServerTime.Time;
        _feedQueue.Enqueue(_amount, _now + _settings.FeedFlightSeconds);
        SendFeedFx(_source, _source, _amount, _now);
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
            // 범위 밖에서 누른 E로 들어오자마자 넣지 않게 요청을 비운다.
            _player.ServerFeed.Cancel();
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

    // 서버 틱마다: 날아가던 목재 도착 → E를 누르는 사람의 가방에서 던져 넣기 → 투입구에서 갈아 팀 돈에 더하기.
    private void HandleTick()
    {
        float _delta = 1f / _tickSystem.TickRate;
        double _now = NetworkManager.ServerTime.Time;
        _hopper.Add(_feedQueue.TakeLanded(_now));

        _isFeeding.Value = FeedFromBackpacks(_delta, _now);
        _isGrinding.Value = GrindStored(_delta);
        _stored.Value = _hopper.Stored;
        _fedTotal.Value = _hopper.TotalAdded;
    }

    private bool FeedFromBackpacks(float _delta, double _now)
    {
        bool _anyFeeding = false;
        // 넣기 강화는 배율(기본 1)이다. 속도는 사람마다 가방 크기로 정한다(FeedRate).
        float _speedMultiplier = _stats.Evaluate(StatType.FeedSpeed, 1f);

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
                _feeder = new Grinder(0f);
                _feeders.Add(_player, _feeder);
            }

            // 꽉 차면 넣을 수 있는 양이 0이라 가방에서 빼지 않는다(목재는 가방에 남는다).
            int _available = Mathf.Min(_player.Backpack.Count.Value, ServerFreeSpace);
            if (!_player.ServerFeed.Continue(_available))
            {
                _feeder.Stop();
                continue;
            }

            _anyFeeding = true;
            // 남은 양이 아니라 넣기 시작한 양으로 정한다. 용량을 넘겨 담아도 정한 초 안에 다 들어간다.
            _feeder.SetWoodPerSecond(FeedRate.PerSecond(_player.Backpack.Capacity.Value, _player.ServerFeed.Load,
                _settings.FeedEmptySeconds, _speedMultiplier, _settings.FeedWoodPerSecond));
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
                SendFeedFx(_player, _player.NetworkObject, _taken, _now);
            }
        }

        return _anyFeeding;
    }

    // 넣을 때마다(틱마다) 보내면 통나무가 너무 많이 날아가 프레임이 떨어지므로, 한 사람당 FEED_FX_INTERVAL마다 모아서 보낸다.
    private void SendFeedFx(UnityEngine.Object _key, NetworkObject _source, int _amount, double _now)
    {
        _feedFx.TryGetValue(_key, out (int pending, double sentAt) _fx);
        _fx.pending += _amount;
        if (_now - _fx.sentAt >= FEED_FX_INTERVAL)
        {
            PlayFeedRpc(new NetworkObjectReference(_source), _fx.pending);
            _fx = (0, _now);
        }

        _feedFx[_key] = _fx;
    }

    private bool GrindStored(float _delta)
    {
        _machineGrinder.SetWoodPerSecond(EvaluateGrindSpeed());
        bool _hasWood = _hopper.Stored > 0;
        int _amount = _machineGrinder.Tick(_delta, _hopper.Stored);
        int _ground = _hopper.Take(_amount);
        if (_ground > 0)
        {
            float _goldPerWood = GoldPerWood.Evaluate(_stats, _settings, NetworkManager.ConnectedClientsIds.Count);
            bool _isLucky = ChanceRoll.Hit(_stats.Evaluate(StatType.DoubleGoldChance, 0f), UnityEngine.Random.value);
            _wallet.AddWood(_payout.Take(_ground, _goldPerWood, _isLucky));
        }

        return _hasWood;
    }

    private float EvaluateGrindSpeed()
    {
        // 사람이 많으면 베는 양도 늘어나므로 분쇄기도 그만큼 빨리 간다. 누가 들어오거나 나가면 다음 틱부터 바로 맞는다.
        return _stats.Evaluate(StatType.GrindSpeed, _settings.GrindWoodPerSecond)
            * PlayerCountScaling.Pick(_settings.GrindSpeedByPlayers, NetworkManager.ConnectedClientsIds.Count);
    }

    private void RemovePlayer(CoopPlayer _player)
    {
        _playersInRange.Remove(_player);
        // 범위를 나가면 넣기를 끈다(다시 와서 E를 눌러야 한다).
        if (_player != null)
        {
            _player.ServerFeed.Cancel();
        }

        if (_player != null && _feeders.TryGetValue(_player, out Grinder _feeder))
        {
            _feeder.Stop();
        }

        _feeders.Remove(_player);
        _feedFx.Remove(_player);
    }

    // 모든 화면: 넣은 사람의 등(가방)에서 투입구로 통나무가 날아가는 연출. 넣은 본인 화면은 머리 위 뒤에서 출발한다.
    [Rpc(SendTo.Everyone)]
    private void PlayFeedRpc(NetworkObjectReference _playerReference, int _amount)
    {
        if (_feedView == null || _settings == null || !_playerReference.TryGet(out NetworkObject _player))
        {
            return;
        }

        // 내 화면 연출(머리 위 뒤에서 출발)은 내 플레이어만. 호스트가 주인인 일꾼은 다른 사람 연출로 그린다.
        bool _isLocal = _player.IsOwner && _player.TryGetComponent(out CoopPlayer _);
        _feedView.Play(_player.transform, _amount, _settings.FeedFlightSeconds, _isLocal);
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

    private void HandleFedTotalChanged(long _previous, long _current)
    {
        _fedTotalView.Value = _current;
    }
}
