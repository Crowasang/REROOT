using R3;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

// 바닥(XZ 평면) 위를 걷는다. 입력의 위쪽(W)이 화면 위쪽이다(카메라 좌우 회전 기준).
public class PlayerMovement : MonoBehaviour
{
    private Rigidbody _rb;
    private PlayerStats _stats;
    private ICameraController _camera;
    private readonly PlayerFacing _facing = new(Vector3.back);
    private Vector3 _moveDirection;

    // 바라보는 방향(XZ, 길이 1). 멈춰 있어도 마지막 방향을 보고, 베는 동안에는 고정된다.
    public Vector3 FacingDirection => _facing.Direction;

    // 실제로 움직이는 빠르기를 최고 속도 대비 0~1로. 나무에 막혀 있으면 입력을 넣어도 0에 가깝다.
    // 달리기 애니메이션이 이 값을 쓴다.
    public float NormalizedSpeed
    {
        get
        {
            if (_stats == null || _stats.MoveSpeed.CurrentValue <= 0f)
            {
                return 0f;
            }

            Vector3 _velocity = _rb.linearVelocity;
            _velocity.y = 0f;
            return Mathf.Clamp01(_velocity.magnitude / _stats.MoveSpeed.CurrentValue);
        }
    }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    // 물리 이동은 물리 단계(FixedUpdate 타이밍)에서 해야 충돌 처리와 맞는다.
    private void Start()
    {
        Observable.EveryUpdate(UnityFrameProvider.FixedUpdate)
            .Where(_ => _stats != null && isActiveAndEnabled)
            .Subscribe(_ => Step())
            .AddTo(this);
    }

    [Inject]
    public void Construct(PlayerStats _stats, ICameraController _camera)
    {
        this._stats = _stats;
        this._camera = _camera;

        // 처음에는 화면 아래쪽(카메라 쪽)을 본다.
        _facing.Aim(PlanarRotation * Vector3.back);
    }

    // 카메라가 없으면(테스트 등) 회전 없음으로 본다.
    private Quaternion PlanarRotation => _camera != null ? _camera.PlanarRotation : Quaternion.identity;

    // PlayerInput(Send Messages)이 Move 액션에서 호출한다.
    public void OnMove(InputValue _value)
    {
        _moveDirection = MoveBasis.ToWorld(_value.Get<Vector2>(), PlanarRotation);
        _facing.OnMove(_moveDirection);
    }

    // 베는 동안 방향을 고정한다. 이동 입력은 위치만 바꾼다.
    public void LockFacing()
    {
        _facing.Lock();
    }

    // 조준: 고정 중이어도 이 방향으로 돌린다.
    public void AimFacing(Vector3 _direction)
    {
        _facing.Aim(_direction);
    }

    // 고정을 풀고, 움직이는 중이면 그 방향을 본다.
    public void UnlockFacing()
    {
        _facing.Unlock(_moveDirection);
    }

    public void Stop()
    {
        _moveDirection = Vector3.zero;
        _rb.linearVelocity = Vector3.zero;
    }

    private void Step()
    {
        // 위치를 직접 옮기면(MovePosition) 나무 틈에 대고 밀 때 겹침을 풀면서 반대편으로 빠져나갈 수 있다.
        // 속도를 주면 물리 엔진이 충돌을 먼저 처리하므로 좁은 틈을 비집고 지나가지 못한다.
        // 강화로 속도가 바뀌어도 바로 반영되도록 매번 현재 값을 읽는다.
        _rb.linearVelocity = _moveDirection * _stats.MoveSpeed.CurrentValue;

        Quaternion _targetRotation = Quaternion.LookRotation(_facing.Direction, Vector3.up);
        _rb.MoveRotation(Quaternion.RotateTowards(_rb.rotation, _targetRotation, _stats.TurnSpeed.CurrentValue * Time.fixedDeltaTime));
    }
}
