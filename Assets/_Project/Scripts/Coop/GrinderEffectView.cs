using DG.Tweening;
using R3;
using UnityEngine;

// 분쇄기 연출(모든 화면). GrinderMachine이 갈고 있다고 알리면 롤러·플라이휠을 돌린다(통나무가 갈리는 파티클은 없다).
// 회전은 DOTween 무한 반복 트윈의 timeScale을 올리고 내려서 부드럽게 시작하고 멈춘다.
public class GrinderEffectView : MonoBehaviour
{
    [SerializeField] private GrinderMachine _machine;
    [SerializeField] private GrinderEffectData _data;

    [Header("회전 부품(로컬 X축)")]
    [SerializeField] private Transform _rollerLeft;
    [SerializeField] private Transform _rollerRight;
    [SerializeField] private Transform _flywheel;

    private Tween _rollerLeftTween;
    private Tween _rollerRightTween;
    private Tween _flywheelTween;
    private Tween _speedTween;
    private float _speedScale;

    private void Awake()
    {
        _rollerLeftTween = CreateSpin(_rollerLeft, _data.RollerDegreesPerSecond);
        _rollerRightTween = CreateSpin(_rollerRight, -_data.RollerDegreesPerSecond);
        _flywheelTween = CreateSpin(_flywheel, _data.FlywheelDegreesPerSecond);

        SetSpinning(false, true);
        _machine.IsGrindingView.Subscribe(_isOn => SetSpinning(_isOn, false)).AddTo(this);
    }

    private void OnDestroy()
    {
        _speedTween?.Kill();
        _rollerLeftTween?.Kill();
        _rollerRightTween?.Kill();
        _flywheelTween?.Kill();
    }

    // 360도를 도는 시간을 속도에서 구해 무한 반복한다. 멈춰 있는 동안은 timeScale 0이라 움직이지 않는다.
    private Tween CreateSpin(Transform _target, float _degreesPerSecond)
    {
        if (_target == null || Mathf.Approximately(_degreesPerSecond, 0f))
        {
            return null;
        }

        float _sign = Mathf.Sign(_degreesPerSecond);
        float _duration = 360f / Mathf.Abs(_degreesPerSecond);
        return _target.DOLocalRotate(new Vector3(360f * _sign, 0f, 0f), _duration, RotateMode.LocalAxisAdd)
            .SetEase(Ease.Linear)
            .SetLoops(-1, LoopType.Incremental)
            .SetLink(_target.gameObject);
    }

    private void SetSpinning(bool _isOn, bool _instant)
    {
        float _target = _isOn ? 1f : 0f;
        float _seconds = _isOn ? _data.SpinUpSeconds : _data.SpinDownSeconds;

        _speedTween?.Kill();
        if (_instant || _seconds <= 0f)
        {
            ApplySpeed(_target);
        }
        else
        {
            _speedTween = DOTween.To(() => _speedScale, ApplySpeed, _target, _seconds)
                .SetEase(Ease.InOutSine)
                .SetLink(gameObject);
        }
    }

    private void ApplySpeed(float _value)
    {
        _speedScale = _value;
        if (_rollerLeftTween != null) _rollerLeftTween.timeScale = _value;
        if (_rollerRightTween != null) _rollerRightTween.timeScale = _value;
        if (_flywheelTween != null) _flywheelTween.timeScale = _value;
    }
}
