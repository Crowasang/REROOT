using DG.Tweening;
using R3;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

// 기울어진 카메라가 플레이어를 따라간다.
// 카메라를 직접 가두지 않고, 카메라가 따라가는 지점(포커스)을 바닥 범위 안에 가둔다.
// 마우스 휠로 카메라 거리를 바꾼다(씬에 정해 둔 처음 거리가 가장 가까운 거리).
public class GameCamera : MonoBehaviour, ICameraController
{
    [SerializeField] private CinemachineCamera _camera;
    [Tooltip("화면을 실제로 그리는 카메라(CinemachineBrain이 붙은 Main Camera). 마우스 위치를 광선으로 바꿀 때 쓴다.")]
    [SerializeField] private Camera _outputCamera;
    [Tooltip("카메라가 실제로 따라가는 지점. 플레이어 위치를 범위 안으로 잘라서 옮긴다.")]
    [SerializeField] private Transform _focus;
    [Tooltip("범위 가장자리에서 포커스를 안쪽으로 들여 둘 거리(x: 좌우, y: 앞뒤). " +
             "화면 절반 정도로 두면 맵 바깥 빈 곳이 덜 보인다.")]
    [SerializeField] private Vector2 _edgeInset = new(9f, 4f);

    [Header("줌 (마우스 휠)")]
    [SerializeField] private InputAction _zoomAction = new("Zoom", InputActionType.PassThrough, "<Mouse>/scroll/y");
    [Tooltip("휠 한 칸에 바뀌는 카메라 거리(m)")]
    [SerializeField] private float _zoomStep = 2f;
    [Tooltip("가장 멀리 뺄 수 있는 카메라 거리(m). 가장 가까운 거리는 PositionComposer에 정해 둔 처음 거리다.")]
    [SerializeField] private float _maxDistance = 28f;
    [Tooltip("한 칸 줌에 걸리는 시간(초)")]
    [SerializeField] private float _zoomDuration = 0.15f;

    private Transform _target;
    private Rect _bounds;
    private bool _hasBounds;
    private CinemachinePositionComposer _composer;
    private float _minDistance;
    private float _targetDistance;

    private void Awake()
    {
        if (_camera == null)
        {
            return;
        }

        _composer = _camera.GetComponent<CinemachinePositionComposer>();
        _minDistance = _composer.CameraDistance;
        _targetDistance = _minDistance;
        _zoomAction.performed += HandleZoom;
    }

    private void OnDestroy()
    {
        _zoomAction.performed -= HandleZoom;
        _zoomAction.Disable();
        DOTween.Kill(this);
    }

    // Cinemachine은 LateUpdate에서 카메라를 옮기므로, 그보다 먼저(Update 단계) 포커스를 옮긴다.
    private void Start()
    {
        Observable.EveryUpdate()
            .Where(_ => _target != null)
            .Subscribe(_ => _focus.position = ClampToBounds(_target.position))
            .AddTo(this);
    }

    public void SetTarget(Transform _target)
    {
        this._target = _target;
        _focus.position = ClampToBounds(_target.position);
        _camera.Follow = _focus;

        // 시작할 때 이전 위치에서 미끄러져 오지 않고 바로 대상 위치에서 시작한다.
        _camera.PreviousStateIsValid = false;
    }

    // rect의 x는 월드 X, y는 월드 Z 범위다.
    public void SetBounds(Rect _rect)
    {
        _bounds = _rect;
        _hasBounds = true;
    }

    // 이 오브젝트(Cinemachine 카메라)의 회전에서 좌우 회전만 뽑는다. 쿼터뷰라면 45도.
    public Quaternion PlanarRotation => Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

    public Ray ScreenPointToRay(Vector2 _screenPosition)
    {
        return _outputCamera.ScreenPointToRay(_screenPosition);
    }

    public void SetZoomEnabled(bool _enabled)
    {
        if (_enabled)
        {
            _zoomAction.Enable();
        }
        else
        {
            _zoomAction.Disable();
        }
    }

    private void HandleZoom(InputAction.CallbackContext _context)
    {
        float _next = CameraZoom.NextDistance(_targetDistance, _context.ReadValue<float>(), _zoomStep, _minDistance, _maxDistance);
        if (Mathf.Approximately(_next, _targetDistance))
        {
            return;
        }

        // 연달아 굴리면 앞 트윈을 끊고 새 목표 거리로 부드럽게 옮긴다.
        _targetDistance = _next;
        DOTween.Kill(this);
        DOTween.To(() => _composer.CameraDistance, _value => _composer.CameraDistance = _value, _targetDistance, _zoomDuration)
            .SetEase(Ease.OutQuad)
            .SetTarget(this);
    }

    private Vector3 ClampToBounds(Vector3 _position)
    {
        if (!_hasBounds)
        {
            return new Vector3(_position.x, 0f, _position.z);
        }

        return new Vector3(
            ClampAxis(_position.x, _bounds.xMin + _edgeInset.x, _bounds.xMax - _edgeInset.x),
            0f,
            ClampAxis(_position.z, _bounds.yMin + _edgeInset.y, _bounds.yMax - _edgeInset.y));
    }

    // 범위가 들여쓰기보다 좁으면 가운데에 고정한다.
    private static float ClampAxis(float _value, float _min, float _max)
    {
        return _min <= _max ? Mathf.Clamp(_value, _min, _max) : (_min + _max) * 0.5f;
    }
}
