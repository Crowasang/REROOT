using DG.Tweening;
using R3;
using UnityEngine;
using UnityEngine.Pool;
using VContainer;

// 정화의 물결 연출(모든 화면). 중심에서 초록 고리가 땅을 타고 퍼지다 끝에서 흐려진다. 동시에 여러 명이 써도 되게 풀에서 꺼낸다.
// 판정은 서버의 PlayerCleansingWave가 하고, SkillEffects가 RPC로 받은 중심만 넘겨준다.
public class CleansingWaveRingView : MonoBehaviour, ICleansingWaveCasts
{
    private const int SEGMENTS = 96;
    private static readonly int COLOR_ID = Shader.PropertyToID("_Color");

    [Tooltip("정점 색을 쓰는 투명 unlit(Sprites/Default)")]
    [SerializeField] private Material _material;

    private readonly Subject<Vector3> _onCast = new();
    private ObjectPool<MeshRenderer> _pool;
    private MaterialPropertyBlock _block;
    private CleansingWaveSettings _settings;
    private Mesh _mesh;

    public Observable<Vector3> OnCast => _onCast;

    [Inject]
    public void Construct(CleansingWaveSettings _settings)
    {
        this._settings = _settings;
    }

    private void Awake()
    {
        _block = new MaterialPropertyBlock();
        _pool = new ObjectPool<MeshRenderer>(CreateRing, _ring => _ring.gameObject.SetActive(true),
            _ring => _ring.gameObject.SetActive(false), _ring => Destroy(_ring.gameObject), false, 2, 4);
    }

    private void OnDestroy()
    {
        DOTween.Kill(this);
        _pool?.Clear();
        _onCast.Dispose();
        if (_mesh != null)
        {
            Destroy(_mesh);
        }
    }

    /// <summary>고리는 서버 판정과 같은 빠르기(일정한 속도)로 퍼져, 고리가 닿는 순간 나무가 쓰러져 보인다.</summary>
    public void Play(Vector3 _center)
    {
        MeshRenderer _ring = _pool.Get();
        _ring.transform.position = new Vector3(_center.x, _settings.RingHeight, _center.z);
        Show(_ring, 0f);
        DOVirtual.Float(0f, 1f, _settings.ExpandSeconds, _progress => Show(_ring, _progress))
            .SetEase(Ease.Linear)
            .SetTarget(this)
            .OnComplete(() => _pool.Release(_ring));
        _onCast.OnNext(_center);
    }

    private void Show(MeshRenderer _ring, float _progress)
    {
        float _radius = Mathf.Max(0.01f, _settings.Radius * _progress);
        _ring.transform.localScale = new Vector3(_radius, 1f, _radius);
        Color _color = _settings.RingColor;
        _color.a *= Mathf.Clamp01((1f - _progress) / _settings.RingFadeRatio);
        _block.SetColor(COLOR_ID, _color);
        _ring.SetPropertyBlock(_block);
    }

    private MeshRenderer CreateRing()
    {
        if (_mesh == null)
        {
            _mesh = CleansingWaveRingMesh.Create(_settings.RingWidth / _settings.Radius, _settings.RingWallHeight, SEGMENTS);
        }

        GameObject _object = new("CleansingWaveRing");
        _object.transform.SetParent(transform, false);
        _object.AddComponent<MeshFilter>().sharedMesh = _mesh;
        MeshRenderer _renderer = _object.AddComponent<MeshRenderer>();
        _renderer.sharedMaterial = _material;
        _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _renderer.receiveShadows = false;
        return _renderer;
    }
}
