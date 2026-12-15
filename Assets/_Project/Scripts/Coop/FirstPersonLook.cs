using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

// 마우스(Look 액션)로 시점을 돌린다. 좌우(yaw)는 몸, 위아래(pitch)는 눈(카메라)만 돌린다.
// Rigidbody가 있는 루트는 돌리지 않는다: 물리 보간이 시점 회전을 한 박자 늦추지 않게 시점은 물리와 따로 둔다.
public class FirstPersonLook : MonoBehaviour
{
    [Tooltip("yaw를 받는 몸. 다른 사람에게는 자식 NetworkTransform으로 이 회전이 보인다.")]
    [SerializeField] private Transform _body;
    [Tooltip("카메라가 붙은 눈 높이 자식(몸의 자식). pitch만 받는다.")]
    [SerializeField] private Transform _eye;

    private CoopSettings _settings;
    private InputAction _lookAction;
    private readonly LookDeltaFilter _deltaFilter = new();
    private Vector2 _yawPitch;

    /// <summary>지금 바라보는 좌우 각도(도). 이동 방향의 기준이다.</summary>
    public float Yaw => _yawPitch.x;

    [Inject]
    public void Construct(CoopSettings _settings)
    {
        this._settings = _settings;
    }

    /// <summary>내 플레이어일 때 Look 액션을 받기 시작한다. 시점은 _startYaw 방향, 수평에서 시작한다.</summary>
    public void Bind(InputAction _lookAction, float _startYaw)
    {
        Unbind();
        _deltaFilter.Reset();
        this._lookAction = _lookAction;
        _yawPitch = new Vector2(_startYaw, 0f);
        ApplyRotation();
        _lookAction.performed += HandleLook;
    }

    /// <summary>시점을 _yaw 방향, 수평으로 돌린다(엔딩 연출에서 몸 방향을 정할 때).</summary>
    public void SetYaw(float _yaw)
    {
        _yawPitch = new Vector2(_yaw, 0f);
        ApplyRotation();
    }

    public void Unbind()
    {
        if (_lookAction == null)
        {
            return;
        }

        _lookAction.performed -= HandleLook;
        _lookAction = null;
    }

    private void OnDestroy()
    {
        Unbind();
    }

    private void HandleLook(InputAction.CallbackContext _context)
    {
        // 커서가 풀려 있을 때(ESC) 마우스를 움직여도 시점이 돌지 않게 한다.
        if (Cursor.lockState != CursorLockMode.Locked)
        {
            return;
        }

        // Pointer.delta는 한 프레임 안에서 누적되어 오므로 새로 늘어난 만큼만 쓴다.
        Vector2 _delta = _deltaFilter.Increment(Time.frameCount, _context.ReadValue<Vector2>());
        _yawPitch = LookAngles.Apply(_yawPitch, _delta, _settings.LookSensitivity, _settings.MinPitch, _settings.MaxPitch);
        ApplyRotation();
    }

    private void ApplyRotation()
    {
        _body.localRotation = Quaternion.Euler(0f, _yawPitch.x, 0f);
        _eye.localRotation = Quaternion.Euler(_yawPitch.y, 0f, 0f);
    }
}
