using System;
using R3;
using UnityEngine;
using UnityEngine.InputSystem;

// Move 액션 값으로 Rigidbody 속도를 정하고, Jump 액션으로 뛴다(내 플레이어만). 앞은 FirstPersonLook이 바라보는 yaw 방향이다.
// 이동 속도는 내 세이브가 아니라 호스트가 계산해 내려 준 값을 읽는다(강화는 팀 공용).
// 위치(높이 포함)는 NetworkTransform이 주인 기준으로 보내므로 점프는 따로 네트워크 일이 없다.
[RequireComponent(typeof(Rigidbody))]
public class FirstPersonMovement : MonoBehaviour
{
    private const float GROUND_PROBE_DISTANCE = 0.12f;
    private const float LANDING_MIN_FALL_SPEED = 1f;

    [SerializeField] private FirstPersonLook _look;
    [Tooltip("발밑 바닥 검사용 캡슐(몸통). 비우면 같은 오브젝트에서 찾는다.")]
    [SerializeField] private CapsuleCollider _body;

    private readonly Subject<Unit> _onMoveInput = new();
    private readonly Subject<Unit> _onJumped = new();
    private readonly Subject<Unit> _onLanded = new();
    // 공중에 뜬 채 연출이 시작될 때 땅을 찾는 거리(m)
    private const float GROUND_SEARCH_DISTANCE = 60f;

    private readonly RaycastHit[] _groundHits = new RaycastHit[8];

    private Rigidbody _rb;
    private InputAction _moveAction;
    private InputAction _jumpAction;
    private Func<float> _speedSource;
    private PlayerStatsData _stats;
    private CompositeDisposable _bindings;
    private Vector2 _input;
    private float _lastJumpPressedTime = float.NegativeInfinity;
    private float _lastGroundedTime = float.NegativeInfinity;
    private bool _wasGrounded = true;

    /// <summary>내가 이동 키를 눌렀을 때(퀘스트 칸이 조작을 익혔는지 본다).</summary>
    public Observable<Unit> OnMoveInput => _onMoveInput;

    /// <summary>내가 뛰어오른 순간(소리용).</summary>
    public Observable<Unit> OnJumped => _onJumped;

    /// <summary>공중에서 땅에 내려선 순간(소리용).</summary>
    public Observable<Unit> OnLanded => _onLanded;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        if (_body == null)
        {
            _body = GetComponent<CapsuleCollider>();
        }
    }

    /// <summary>내 플레이어일 때 Move·Jump 액션을 받고 물리 단계마다 속도를 정하기 시작한다. _speedSource는 호스트가 정한 이동 속도를 돌려준다.</summary>
    public void Bind(InputAction _moveAction, InputAction _jumpAction, Func<float> _speedSource, PlayerStatsData _stats)
    {
        Unbind();
        this._moveAction = _moveAction;
        this._jumpAction = _jumpAction;
        this._speedSource = _speedSource;
        this._stats = _stats;
        _moveAction.performed += HandleMove;
        _moveAction.canceled += HandleMove;
        _jumpAction.performed += HandleJump;

        _bindings = new CompositeDisposable();
        // 물리 이동은 물리 단계(FixedUpdate 타이밍)에서 해야 충돌 처리와 맞는다.
        Observable.EveryUpdate(UnityFrameProvider.FixedUpdate).Subscribe(_ => Step()).AddTo(_bindings);
    }

    public void Unbind()
    {
        if (_moveAction != null)
        {
            _moveAction.performed -= HandleMove;
            _moveAction.canceled -= HandleMove;
            _moveAction = null;
        }

        if (_jumpAction != null)
        {
            _jumpAction.performed -= HandleJump;
            _jumpAction = null;
        }

        _bindings?.Dispose();
        _bindings = null;
        _speedSource = null;
        _input = Vector2.zero;
        _lastJumpPressedTime = float.NegativeInfinity;
    }

    private void OnDestroy()
    {
        Unbind();
        _onMoveInput.Dispose();
        _onJumped.Dispose();
        _onLanded.Dispose();
    }

    private void HandleMove(InputAction.CallbackContext _context)
    {
        _input = _context.ReadValue<Vector2>();
        if (_input != Vector2.zero)
        {
            _onMoveInput.OnNext(Unit.Default);
        }
    }

    private void HandleJump(InputAction.CallbackContext _context)
    {
        _lastJumpPressedTime = Time.time;
    }

    private void Step()
    {
        float _now = Time.time;
        float _fallSpeed = -_rb.linearVelocity.y;
        bool _isGrounded = IsGrounded();
        if (_isGrounded)
        {
            _lastGroundedTime = _now;
            if (!_wasGrounded && _fallSpeed > LANDING_MIN_FALL_SPEED)
            {
                _onLanded.OnNext(Unit.Default);
            }
        }

        _wasGrounded = _isGrounded;

        // 위치를 직접 옮기지 않고 속도를 준다: 물리 엔진이 충돌을 먼저 처리해 나무를 뚫지 않는다. 떨어지는 속도(y)는 그대로 둔다.
        Vector3 _velocity = FirstPersonMove.Velocity(_input, _look.Yaw, _speedSource());
        _velocity.y = _rb.linearVelocity.y;

        if (FirstPersonJump.CanJump(_now - _lastJumpPressedTime, _now - _lastGroundedTime, _stats.JumpBufferSeconds, _stats.CoyoteSeconds))
        {
            // 한 번 누름·한 번 땅 밟음으로 한 번만 뛴다(2단 점프 없음).
            _lastJumpPressedTime = float.NegativeInfinity;
            _lastGroundedTime = float.NegativeInfinity;
            _velocity.y = FirstPersonJump.LaunchSpeed(_stats.JumpHeight, Physics.gravity.y, _stats.AirGravityScale);
            _wasGrounded = false;
            _onJumped.OnNext(Unit.Default);
        }
        else if (!_isGrounded)
        {
            // 공중에서는 중력을 줄여 붕 뜨게 한다(전역 중력은 통나무도 쓰므로 바꾸지 않는다).
            _velocity += FirstPersonJump.AirLift(Physics.gravity, _stats.AirGravityScale) * Time.fixedDeltaTime;
        }

        _rb.linearVelocity = _velocity;
    }

    /// <summary>지금 자리 바로 아래 땅(뿌리·물건 위 포함). 아래에 아무것도 없으면 지금 자리.</summary>
    public Vector3 GroundPoint()
    {
        Vector3 _origin = transform.TransformPoint(_body.center);
        int _count = Physics.RaycastNonAlloc(_origin, Vector3.down, _groundHits, GROUND_SEARCH_DISTANCE, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float _nearest = float.PositiveInfinity;
        for (int _i = 0; _i < _count; _i++)
        {
            if (_groundHits[_i].rigidbody != _rb)
            {
                _nearest = Mathf.Min(_nearest, _groundHits[_i].distance);
            }
        }

        return float.IsInfinity(_nearest) ? transform.position : new Vector3(transform.position.x, _origin.y - _nearest, transform.position.z);
    }

    // 몸통 캡슐 아래 반구에서 아래로 작은 구를 쏴 발밑에 무엇이 있는지 본다. 내 몸과 트리거는 빼고 센다.
    private bool IsGrounded()
    {
        float _radius = _body.radius * 0.9f;
        Vector3 _origin = transform.TransformPoint(_body.center) + Vector3.down * (_body.height * 0.5f - _body.radius);
        int _count = Physics.SphereCastNonAlloc(_origin, _radius, Vector3.down, _groundHits,
            _body.radius - _radius + GROUND_PROBE_DISTANCE, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int _i = 0; _i < _count; _i++)
        {
            if (_groundHits[_i].rigidbody != _rb)
            {
                return true;
            }
        }

        return false;
    }
}
