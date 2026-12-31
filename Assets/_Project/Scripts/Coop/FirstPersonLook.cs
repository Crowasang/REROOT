using DG.Tweening;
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
    private ISettingsService _playerSettings;
    private InputAction _lookAction;
    private readonly LookDeltaFilter _deltaFilter = new();
    private Vector2 _yawPitch;
    // 타격 순간 화면이 튕기는 각도(x 위아래, y 기울기). 시점 값에는 섞지 않고 눈에만 더한다.
    private Vector2 _kick;
    private Tween _kickTween;

    /// <summary>지금 바라보는 좌우 각도(도). 이동 방향의 기준이다.</summary>
    public float Yaw => _yawPitch.x;

    [Inject]
    public void Construct(CoopSettings _settings, ISettingsService _playerSettings)
    {
        this._settings = _settings;
        this._playerSettings = _playerSettings;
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

    /// <summary>화면을 _degrees(x 위아래, y 기울기)만큼 튕겼다가 _seconds 동안 제자리로 돌린다. 설정에서 화면 흔들림을 껐으면 하지 않는다.</summary>
    public void Kick(Vector2 _degrees, float _seconds)
    {
        if (!_playerSettings.HasScreenShake.CurrentValue)
        {
            return;
        }

        _kickTween?.Kill();
        _kickTween = DOVirtual.Float(1f, 0f, _seconds, _ratio =>
        {
            _kick = _degrees * _ratio;
            ApplyRotation();
        }).SetEase(Ease.OutQuad).SetLink(gameObject);
    }

    public void Unbind()
    {
        _kickTween?.Kill();
        _kick = Vector2.zero;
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
        _yawPitch = LookAngles.Apply(_yawPitch, _delta, _settings.LookSensitivity * _playerSettings.MouseSensitivity.CurrentValue,
            _settings.MinPitch, _settings.MaxPitch, _playerSettings.IsLookInverted.CurrentValue);
        ApplyRotation();
    }

    private void ApplyRotation()
    {
        _body.localRotation = Quaternion.Euler(0f, _yawPitch.x, 0f);
        _eye.localRotation = Quaternion.Euler(_yawPitch.y + _kick.x, 0f, _kick.y);
    }
}
