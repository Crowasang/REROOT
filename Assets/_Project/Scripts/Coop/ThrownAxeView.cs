using DG.Tweening;
using UnityEngine;
using UnityEngine.Pool;

// 날린 도끼 연출(모든 화면). 풀에서 꺼낸 도끼 모델이 서버 판정과 같은 길(ThrownAxePath)로 돌면서 갔다가 주인에게 돌아온다.
// 판정은 서버의 AxeThrowSkill이 하고, SkillEffects가 RPC로 받은 길만 넘겨준다.
public class ThrownAxeView : MonoBehaviour
{
    [Tooltip("날아가는 도끼 모델(플레이어 도끼와 같은 모델)")]
    [SerializeField] private GameObject _axeModel;
    [Tooltip("돌아올 자리: 주인 발밑에서 이만큼 위(손 높이)")]
    [SerializeField] private float _returnHeight = 1.2f;

    [Header("꼬리 빛(멀리서도 보이게)")]
    [Tooltip("꼬리 머티리얼(정점 색을 쓰는 unlit, 색을 1보다 크게 하면 블룸으로 빛난다)")]
    [SerializeField] private Material _trailMaterial;
    [SerializeField] private Color _trailColor = new(1f, 0.85f, 0.5f, 0.9f);
    [SerializeField, Min(0.01f)] private float _trailTime = 0.25f;
    [SerializeField, Min(0.01f)] private float _trailWidth = 0.5f;

    private ObjectPool<Transform> _pool;

    private void Awake()
    {
        _pool = new ObjectPool<Transform>(CreateAxe, _axe => _axe.gameObject.SetActive(true), _axe => _axe.gameObject.SetActive(false), _axe => Destroy(_axe.gameObject));
    }

    private void OnDestroy()
    {
        _pool?.Clear();
    }

    /// <summary>owner가 없으면(나갔으면) 시작점으로 돌아온다. spin은 1초에 도는 각도.</summary>
    public void Play(Transform _owner, Vector3 _start, Vector3 _far, float _duration, float _spin)
    {
        if (_axeModel == null)
        {
            return;
        }

        Transform _axe = _pool.Get();
        Vector3 _axis = Vector3.Cross(Vector3.up, _far - _start).normalized;
        if (_axis.sqrMagnitude < 0.0001f)
        {
            _axis = Vector3.right;
        }

        Quaternion _baseRotation = Quaternion.LookRotation(_far - _start, Vector3.up);
        _axe.SetPositionAndRotation(_start, _baseRotation);
        // 풀에서 꺼낸 도끼가 지난번 자리에서 이어진 꼬리를 그리지 않게 비운다.
        if (_axe.TryGetComponent(out TrailRenderer _trail))
        {
            _trail.Clear();
        }

        DOVirtual.Float(0f, 1f, _duration, _t =>
            {
                Vector3 _returnPoint = _owner != null ? _owner.position + Vector3.up * _returnHeight : _start;
                _axe.SetPositionAndRotation(
                    ThrownAxePath.Position(_start, _far, _returnPoint, _t),
                    Quaternion.AngleAxis(_spin * _duration * _t, _axis) * _baseRotation);
            })
            .SetEase(Ease.Linear)
            .SetLink(gameObject)
            .OnComplete(() => _pool.Release(_axe));
    }

    private Transform CreateAxe()
    {
        GameObject _axe = Instantiate(_axeModel, transform);
        _axe.name = "ThrownAxe";
        foreach (Collider _collider in _axe.GetComponentsInChildren<Collider>())
        {
            _collider.enabled = false;
        }

        if (_trailMaterial != null)
        {
            var _trail = _axe.AddComponent<TrailRenderer>();
            _trail.sharedMaterial = _trailMaterial;
            _trail.time = _trailTime;
            _trail.widthMultiplier = _trailWidth;
            _trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            Color _end = _trailColor;
            _end.a = 0f;
            _trail.startColor = _trailColor;
            _trail.endColor = _end;
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.receiveShadows = false;
        }

        return _axe.transform;
    }
}
