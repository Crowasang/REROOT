using System;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 운반 드론. 서버가 움직이고(서버 권한 NetworkTransform이 모두에게 보낸다) 가방이 가장 많은 사람에게 날아가
// 가방의 일부를 가져와 분쇄기에 넣는다. 분쇄기가 꽉 차서 다 못 넣으면 남은 양을 들고 기다렸다가 다시 넣는다.
// 대상이 나가거나 가방이 비면 다른 사람을 고르고, 없으면 분쇄기 위로 돌아간다.
public class HaulerDrone : NetworkBehaviour
{
    private enum State
    {
        Home,
        ToPlayer,
        ToHome,
    }

    [Tooltip("가방에서 가져갈 때 대상 플레이어 발밑에서 이만큼 위로 간다")]
    [SerializeField] private float _playerHoverHeight = 2.5f;

    private HaulerFleet _fleet;
    private IGrindZone _grindZone;
    private IStatService _stats;
    private CoopSettings _settings;
    private IDisposable _moveSubscription;
    private State _state;
    private PlayerBackpack _target;
    private int _carried;

    [Inject]
    public void Construct(HaulerFleet _fleet, IGrindZone _grindZone, IStatService _stats, CoopSettings _settings)
    {
        this._fleet = _fleet;
        this._grindZone = _grindZone;
        this._stats = _stats;
        this._settings = _settings;
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer)
        {
            return;
        }

        // 풀에서 다시 꺼낸 드론도 빈 손으로 집에서 시작한다.
        _state = State.Home;
        _target = null;
        _carried = 0;
        _moveSubscription?.Dispose();
        _moveSubscription = Observable.EveryUpdate().Subscribe(_ => ServerStep());
    }

    public override void OnNetworkDespawn()
    {
        _moveSubscription?.Dispose();
        _moveSubscription = null;
        _fleet?.ServerRelease(this);
        _target = null;
    }

    public override void OnDestroy()
    {
        _moveSubscription?.Dispose();
        base.OnDestroy();
    }

    private void ServerStep()
    {
        switch (_state)
        {
            case State.Home:
                StepHome();
                break;
            case State.ToPlayer:
                StepToPlayer();
                break;
            case State.ToHome:
                if (MoveTowards(_grindZone.DropPoint))
                {
                    _state = State.Home;
                }

                break;
        }
    }

    // 집(분쇄기 투입구 위): 들고 온 목재를 넣고, 다 넣었으면 다음 대상을 고른다.
    private void StepHome()
    {
        MoveTowards(_grindZone.DropPoint);
        if (_carried > 0)
        {
            _carried -= _grindZone.ServerAdd(_carried);
            return;
        }

        _target = _fleet.ServerClaimTarget(this);
        if (_target != null)
        {
            _state = State.ToPlayer;
        }
    }

    private void StepToPlayer()
    {
        if (!IsTargetValid())
        {
            _target = _fleet.ServerClaimTarget(this);
            if (_target == null)
            {
                _state = State.ToHome;
                return;
            }
        }

        // 머리 위 가로 거리 안에 들어오면 높이와 상관없이 가져간다. 내려오다 플레이어가 움직이면 다시 높이 올라가 놓치던 문제를 막는다.
        bool _isReached = MoveTowards(_target.transform.position + Vector3.up * _playerHoverHeight);
        if (!_isReached && !HaulerTargeting.IsInPickupRange(transform.position, _target.transform.position, _settings.HaulerPickupRadius))
        {
            return;
        }

        float _ratio = _stats.Evaluate(StatType.HaulerTakeRatio, _settings.HaulerTakeRatio);
        _carried += _target.ServerTake(HaulerTargeting.TakeAmount(_target.Count.Value, _ratio));
        _fleet.ServerRelease(this);
        _target = null;
        _state = State.ToHome;
    }

    private bool IsTargetValid()
    {
        return _target != null && _target.IsSpawned && _target.Count.Value > 0;
    }

    // 높이 HaulerFlyHeight로 곧게 날고, 목적지 가까이에서만 내려간다. 닿았으면 true.
    private bool MoveTowards(Vector3 _destination)
    {
        Vector3 _position = transform.position;
        float _reach = _settings.HaulerReachDistance;
        Vector3 _flat = new(_destination.x - _position.x, 0f, _destination.z - _position.z);
        bool _isNear = _flat.sqrMagnitude <= _reach * _reach * 4f;
        Vector3 _waypoint = _isNear ? _destination : new Vector3(_destination.x, Mathf.Max(_destination.y, _settings.HaulerFlyHeight), _destination.z);

        float _speed = Mathf.Max(0.1f, _stats.Evaluate(StatType.HaulerSpeed, _settings.HaulerSpeed));
        Vector3 _next = Vector3.MoveTowards(_position, _waypoint, _speed * Time.deltaTime);
        Vector3 _heading = new(_next.x - _position.x, 0f, _next.z - _position.z);
        Quaternion _rotation = _heading.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(_heading, Vector3.up) : transform.rotation;
        transform.SetPositionAndRotation(_next, _rotation);

        return (_destination - _next).sqrMagnitude <= _reach * _reach;
    }
}
