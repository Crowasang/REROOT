using UnityEngine;

// 엔딩 심기 연출에 쓰는 씬 물체: 연출 카메라(평소 꺼 둠, AudioListener 없음), 빛나는 씨앗, 싹, 심는 사람이 내려놓은 도끼.
// 자리는 분쇄기(_grinder) 기준으로 EndingStage가 계산한다. 언제 무엇을 할지는 EndingCinematicPresenter가 정한다.
public class EndingCinematicView : MonoBehaviour
{
    [Tooltip("연출 카메라. 평소에는 꺼 둔다. 소리는 플레이어의 AudioListener가 듣는다.")]
    [SerializeField] private Camera _camera;
    [Tooltip("심는 사람이 오른손에 쥐는 빛나는 씨앗")]
    [SerializeField] private Transform _seed;
    [Tooltip("씨앗을 심은 자리에서 자라는 싹. 처음 크기는 0.")]
    [SerializeField] private Transform _sprout;
    [Tooltip("심는 사람이 땅에 내려놓은 도끼(누운 모습, 앞 방향 = 손잡이 방향)")]
    [SerializeField] private Transform _groundAxe;
    [Tooltip("분쇄기. 심는 자리·서는 자리·카메라 자리의 기준(위치와 앞 방향).")]
    [SerializeField] private Transform _grinder;

    /// <summary>내려놓는 도끼도 손에 든 것과 같은 단계로 보인다. CoopLifetimeScope가 컨테이너를 만든 뒤 부른다.</summary>
    public void BindGroundAxe(IAxeTier _tier, AxeSkinSettings _skins)
    {
        if (!_groundAxe.TryGetComponent(out AxeSkinView _axe))
        {
            _axe = _groundAxe.gameObject.AddComponent<AxeSkinView>();
        }

        _axe.Construct(_tier, _skins);
    }

    public Camera Camera => _camera;
    public Vector3 GrinderPosition => _grinder.position;
    public Vector3 GrinderFront => _grinder.forward;

    // 화각을 바꾸기 전 값(0 = 바꾼 적 없음)
    private float _defaultFov;

    private void Awake()
    {
        SetCameraActive(false);
        HideSeed();
        HideSprout();
        HideGroundAxe();
    }

    public void SetCameraActive(bool _isActive)
    {
        _camera.enabled = _isActive;
    }

    public void SetCameraPose(Vector3 _position, Vector3 _lookAt)
    {
        _camera.transform.SetPositionAndRotation(_position, Quaternion.LookRotation(_lookAt - _position, Vector3.up));
    }

    public void SetCameraFov(float _fov)
    {
        if (_defaultFov <= 0f)
        {
            _defaultFov = _camera.fieldOfView;
        }

        _camera.fieldOfView = _fov;
    }

    /// <summary>화각을 씬에 놓은 값으로 되돌린다.</summary>
    public void ResetCameraFov()
    {
        if (_defaultFov > 0f)
        {
            _camera.fieldOfView = _defaultFov;
        }
    }

    public void ShowSeed(Vector3 _position)
    {
        _seed.gameObject.SetActive(true);
        _seed.position = _position;
    }

    public void HideSeed()
    {
        _seed.gameObject.SetActive(false);
    }

    public void ShowSprout(Vector3 _position, float _scale)
    {
        _sprout.gameObject.SetActive(_scale > 0f);
        _sprout.position = _position;
        _sprout.localScale = Vector3.one * _scale;
    }

    public void HideSprout()
    {
        ShowSprout(_sprout.position, 0f);
    }

    public void ShowGroundAxe(Vector3 _position, Vector3 _forward)
    {
        _groundAxe.gameObject.SetActive(true);
        _groundAxe.SetPositionAndRotation(_position, Quaternion.LookRotation(_forward, Vector3.up));
    }

    public void HideGroundAxe()
    {
        _groundAxe.gameObject.SetActive(false);
    }
}
