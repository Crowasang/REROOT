using System.Collections.Generic;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 일꾼 한 명(서버가 움직인다). 나무를 골라 걸어가 베고, 가방이 차면 분쇄기 옆 자기 자리로 와서 플레이어 E 넣기와 같은 빠르기로 넣는다.
// 판단은 CrewBrain, 나무 찾기는 CrewTreeFinder. 위치는 서버 권한 NetworkTransform이 모든 화면에 보낸다.
// 팀 강화 중 공격력·공격 속도·이동 속도·가방만 받는다(스킬·치명타·범위·마지막 운반 강화·순간이동은 받지 않는다).
public class CrewWorker : NetworkBehaviour, ICrewMember
{
    [SerializeField] private CrewAnimator _animator;

    private ICrewRoster _roster;
    private CrewTreeFinder _finder;
    private CrewSearchTurn _searchTurn;
    private IForest _forest;
    private IStatService _stats;
    private ServerHitDealer _hitDealer;
    private IGrindZone _grindZone;
    private CrewSettings _settings;
    private CoopSettings _coopSettings;
    private PlayerStatsData _playerStats;
    private ICoopRun _run;

    private readonly CompositeDisposable _serverDisposables = new();
    private Backpack _backpack;
    private Grinder _feeder;
    // 이번에 넣기 시작한 양. 넣는 속도를 이 양으로 정한다(FeedRequest.Load와 같은 뜻).
    private int _feedLoad;
    private CrewState _state = CrewState.Idle;
    private int _target = -1;
    private float _swingTimer;
    private bool _hitPending;
    private bool _feedDone;
    private bool _swingStart;
    private float _retryAt;
    private bool _isServerActive;
    // 강화가 바뀔 때만 다시 계산한다(매 프레임 Evaluate 하지 않게).
    private float _moveSpeed;
    private float _swingsPerSecond;
    private float _damageShare;
    private float _damageCarry;
    private int _damage;
    private float _attackRadius;
    private readonly List<int> _hitTargets = new();
    private float _feedMultiplier;

    public int Slot { get; private set; } = -1;
    public Vector3 Position => transform.position;
    public int WoodCount => _backpack?.Count ?? 0;

    [Inject]
    public void Construct(ICrewRoster _roster, CrewTreeFinder _finder, CrewSearchTurn _searchTurn, IForest _forest, IStatService _stats, ServerHitDealer _hitDealer,
        IGrindZone _grindZone, CrewSettings _settings, CoopSettings _coopSettings, PlayerStatsData _playerStats, ICoopRun _run)
    {
        this._roster = _roster;
        this._finder = _finder;
        this._searchTurn = _searchTurn;
        this._forest = _forest;
        this._stats = _stats;
        this._hitDealer = _hitDealer;
        this._grindZone = _grindZone;
        this._settings = _settings;
        this._coopSettings = _coopSettings;
        this._playerStats = _playerStats;
        this._run = _run;
    }

    /// <summary>서버 전용. 스폰 직후 순번을 정하고 일을 시작한다.</summary>
    public void ServerInit(int _slot)
    {
        if (!IsServer)
        {
            return;
        }

        Slot = _slot;
        _backpack = new Backpack(Capacity());
        _feeder = new Grinder(0f);
        _state = CrewState.Idle;
        _target = -1;
        _swingTimer = 0f;
        _hitPending = false;
        _feedDone = false;
        _damageCarry = 0f;
        _roster.Add(this);
        _isServerActive = true;
        RefreshStats();
        _stats.OnChanged.Subscribe(_ => RefreshStats()).AddTo(_serverDisposables);
        Observable.EveryUpdate().Subscribe(_ => ServerStep(Time.deltaTime)).AddTo(_serverDisposables);
    }

    public override void OnNetworkDespawn()
    {
        ServerStop();
    }

    public override void OnDestroy()
    {
        ServerStop();
        _serverDisposables.Dispose();
        base.OnDestroy();
    }

    public int ServerAddAll(int _amount)
    {
        return _backpack?.AddAll(_amount) ?? 0;
    }

    public int ServerTake(int _amount)
    {
        return _backpack?.Take(_amount) ?? 0;
    }

    private void ServerStop()
    {
        if (!_isServerActive)
        {
            return;
        }

        _isServerActive = false;
        _serverDisposables.Clear();
        ReleaseTarget();
        _roster.Remove(this);
    }

    private void ServerStep(float _delta)
    {
        if (_target >= 0 && !_forest.IsStanding(_target))
        {
            ReleaseTarget();
        }

        Vector3 _position = transform.position;
        bool _hasTarget = _target >= 0;
        Vector3 _treePosition = _hasTarget ? _forest.PlacementOf(_target).Position : _position;
        Vector3 _stand = StandPoint();
        var _snapshot = new CrewSnapshot(
            CrewMath.CanWork(_run.State.CurrentValue),
            _hasTarget,
            _hasTarget,
            _hasTarget && FlatDistance(_position, _treePosition) <= _settings.ChopDistance + 0.05f,
            _backpack.IsFull,
            _backpack.Count <= 0,
            FlatDistance(_position, _stand) <= _settings.UnloadDistance,
            _feedDone);

        CrewState _next = CrewBrain.Next(_state, _snapshot);
        if (_next != _state)
        {
            EnterState(_next);
        }

        switch (_state)
        {
            case CrewState.Idle:
                MoveTowards(_stand, 0.2f, _delta);
                break;
            case CrewState.GoToTree:
                // 다시 찾아도 되는 때인데 이번 프레임은 다른 일꾼 차례면, 그 자리에서 다음 프레임을 기다린다.
                if (_target < 0 && Time.time >= _retryAt && !_searchTurn.TryTake(Time.frameCount))
                {
                    break;
                }

                if (_target < 0 && !TryAssignTree(_position))
                {
                    EnterState(CrewBrain.WhenNoTree(_backpack.Count <= 0));
                    MoveTowards(_stand, 0.2f, _delta);
                    break;
                }

                MoveTowards(_forest.PlacementOf(_target).Position, _settings.ChopDistance, _delta);
                break;
            case CrewState.Chop:
                Chop(_treePosition, _delta);
                break;
            case CrewState.GoToGrinder:
                MoveTowards(_stand, 0.2f, _delta);
                break;
            case CrewState.Unload:
                Unload(_delta);
                break;
        }
    }

    private void EnterState(CrewState _next)
    {
        _state = _next;
        _swingTimer = 0f;
        _hitPending = false;
        _swingStart = _next == CrewState.Chop;
        if (_next == CrewState.Unload)
        {
            _feedDone = false;
            _feedLoad = 0;
            _feeder.Stop();
        }

        // 분쇄기로 돌아갈 때는 맡은 나무를 내놓는다(다른 일꾼이 이어서 벨 수 있게).
        if (_next == CrewState.GoToGrinder || _next == CrewState.Idle)
        {
            ReleaseTarget();
        }
    }

    private void Chop(Vector3 _treePosition, float _delta)
    {
        Face(_treePosition, _delta);
        float _interval = 1f / _swingsPerSecond;
        _swingTimer += _delta;
        // 휘두르기 시작에 애니를 틀고, 반쯤(클립 타격 프레임 50%)에 맞힌다.
        if (_swingStart || _swingTimer >= _interval)
        {
            _swingStart = false;
            _swingTimer = 0f;
            _hitPending = true;
            _animator.ServerSwing(_swingsPerSecond);
        }

        if (_hitPending && _swingTimer >= _interval * 0.5f)
        {
            _hitPending = false;
            // 공격 범위는 플레이어와 같이 받는다(스킬·치명타·두 번 치기는 없다). 노린 나무를 가운데 두고 둘레를 함께 친다.
            int _scaled = PlayerCountScaling.ScaleDamage(_damage, NetworkManager.ConnectedClientsIds.Count, _coopSettings.HpPerExtraPlayer);
            // 피해가 모자란 휘두르기(0)도 쳐서 매번 나무가 흔들리고 소리가 난다. 체력은 모인 만큼만 준다.
            int _dealt = CrewMath.TakeDamage(_scaled, _damageShare, ref _damageCarry);
            _forest.QueryHittable(_treePosition, _attackRadius, _hitTargets);
            foreach (int _index in _hitTargets)
            {
                // 유물 나무는 플레이어가 찾아 벤다. 범위가 넓어지면 옆의 유물까지 닿으므로 여기서도 거른다.
                if (_forest.IsRelic(_index))
                {
                    continue;
                }

                _hitDealer.DealTree(CrewIds.ToAttackerId(Slot), _index, _dealt, 0f, 1f);
            }

            _hitTargets.Clear();
        }
    }

    // 나무를 못 찾으면 1초 뒤에 다시 찾는다(빈 숲을 매 프레임 넓게 뒤지지 않게).
    private bool TryAssignTree(Vector3 _position)
    {
        if (Time.time < _retryAt)
        {
            return false;
        }

        // 일꾼 자신에게서 가장 가까운 나무로 간다(멀리 걸어가지 않게).
        if (_finder.TryAssign(_position, out _target))
        {
            return true;
        }

        _target = -1;
        _retryAt = Time.time + 1f;
        return false;
    }

    private void Unload(float _delta)
    {
        Face(_grindZone.DropPoint, _delta);
        _feedLoad = Mathf.Max(_feedLoad, _backpack.Count);
        _feeder.SetWoodPerSecond(FeedRate.PerSecond(_backpack.Capacity, _feedLoad, _coopSettings.FeedEmptySeconds, _feedMultiplier, _coopSettings.FeedWoodPerSecond));
        int _available = Mathf.Min(_backpack.Count, _grindZone.ServerFreeSpace);
        int _amount = _feeder.Tick(_delta, _available);
        if (_amount > 0)
        {
            int _taken = _backpack.Take(_amount);
            _grindZone.ServerFeed(NetworkObject, _taken);
        }

        if (_backpack.Count <= 0)
        {
            _feedDone = true;
        }
    }

    private void MoveTowards(Vector3 _destination, float _stopDistance, float _delta)
    {
        Vector3 _position = transform.position;
        Vector3 _flat = new Vector3(_destination.x - _position.x, 0f, _destination.z - _position.z);
        float _distance = _flat.magnitude;
        if (_distance <= _stopDistance)
        {
            return;
        }

        Face(_destination, _delta);
        float _step = Mathf.Min(_moveSpeed * _delta, _distance - _stopDistance);
        Vector3 _next = _position + _flat / _distance * _step;
        _next.y = 0f;
        transform.position = _next;
    }

    private void Face(Vector3 _point, float _delta)
    {
        Vector3 _flat = new Vector3(_point.x - transform.position.x, 0f, _point.z - transform.position.z);
        if (_flat.sqrMagnitude < 0.0001f)
        {
            return;
        }

        Quaternion _look = Quaternion.LookRotation(_flat);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, _look, _settings.TurnSpeedDegrees * _delta);
    }

    private void ReleaseTarget()
    {
        if (_target >= 0)
        {
            _roster?.Release(_target);
            _target = -1;
        }
    }

    // 분쇄기(투입구) 둘레 자기 자리. 일꾼마다 각도가 다르다.
    private Vector3 StandPoint()
    {
        Vector3 _center = _grindZone.DropPoint;
        int _count = Mathf.Max(1, _settings.MaxCrew);
        float _angle = (Slot + 0.5f) / _count * Mathf.PI * 2f;
        return new Vector3(_center.x + Mathf.Cos(_angle) * _settings.GrinderStandRadius, 0f, _center.z + Mathf.Sin(_angle) * _settings.GrinderStandRadius);
    }

    private static float FlatDistance(Vector3 _a, Vector3 _b)
    {
        float _dx = _a.x - _b.x;
        float _dz = _a.z - _b.z;
        return Mathf.Sqrt(_dx * _dx + _dz * _dz);
    }

    private int Capacity()
    {
        return Mathf.Max(1, Mathf.RoundToInt(_stats.Evaluate(StatType.BackpackCapacity, _coopSettings.BackpackCapacity)));
    }

    private void RefreshStats()
    {
        _backpack.SetCapacity(Capacity());
        _moveSpeed = _stats.Evaluate(StatType.MoveSpeed, _playerStats.MoveSpeed);
        float _attacksPerSecond = _stats.Evaluate(StatType.AttacksPerSecond, _playerStats.AttacksPerSecond);
        float _efficiency = _stats.Evaluate(StatType.CrewEfficiency, _settings.BaseEfficiency);
        // 한 번의 피해는 기본 효율 / 기본 비율로 고정(플레이어의 절반), 작업 속도 강화는 휘두르기만 빠르게 한다. 초당 피해 = 효율.
        float _swingRatio = CrewMath.SwingRatio(_settings.SwingSpeedRatio, _efficiency, _settings.BaseEfficiency);
        _swingsPerSecond = 1f / CrewMath.SwingInterval(_attacksPerSecond, _swingRatio);
        _damageShare = CrewMath.DamageShare(_settings.BaseEfficiency, _settings.SwingSpeedRatio);
        _damage = Mathf.Max(1, Mathf.RoundToInt(_stats.Evaluate(StatType.AttackDamage, _playerStats.Damage)));
        _attackRadius = _stats.Evaluate(StatType.AttackRadius, _playerStats.AttackRadius) * _settings.AttackRadiusShare;
        _feedMultiplier = _stats.Evaluate(StatType.FeedSpeed, 1f);
        _animator.ServerSetMoveSpeed(_moveSpeed);
    }
}
