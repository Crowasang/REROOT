using System;
using R3;
using UnityEngine;
using UnityEngine.InputSystem;

// Move 액션 값으로 Rigidbody 속도를 정한다(내 플레이어만). 앞은 FirstPersonLook이 바라보는 yaw 방향이다.
// 이동 속도는 내 세이브가 아니라 호스트가 계산해 내려 준 값을 읽는다(강화는 팀 공용).
[RequireComponent(typeof(Rigidbody))]
public class FirstPersonMovement : MonoBehaviour
{
    [SerializeField] private FirstPersonLook _look;

    private Rigidbody _rb;
    private InputAction _moveAction;
    private Func<float> _speedSource;
    private CompositeDisposable _bindings;
    private Vector2 _input;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    /// <summary>내 플레이어일 때 Move 액션을 받고 물리 단계마다 속도를 정하기 시작한다. _speedSource는 호스트가 정한 이동 속도를 돌려준다.</summary>
    public void Bind(InputAction _moveAction, Func<float> _speedSource)
    {
        Unbind();
        this._moveAction = _moveAction;
        this._speedSource = _speedSource;
        _moveAction.performed += HandleMove;
        _moveAction.canceled += HandleMove;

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

        _bindings?.Dispose();
        _bindings = null;
        _speedSource = null;
        _input = Vector2.zero;
    }

    private void OnDestroy()
    {
        Unbind();
    }

    private void HandleMove(InputAction.CallbackContext _context)
    {
        _input = _context.ReadValue<Vector2>();
    }

    private void Step()
    {
        // 위치를 직접 옮기지 않고 속도를 준다: 물리 엔진이 충돌을 먼저 처리해 나무를 뚫지 않는다. 떨어지는 속도(y)는 그대로 둔다.
        Vector3 _velocity = FirstPersonMove.Velocity(_input, _look.Yaw, _speedSource());
        _velocity.y = _rb.linearVelocity.y;
        _rb.linearVelocity = _velocity;
    }
}
