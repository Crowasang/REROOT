using DG.Tweening;
using R3;
using UnityEngine;
using UnityEngine.Pool;
using VContainer;

// 정화의 물결 연출(모든 화면). 중심에서 초록 고리가 땅을 타고 퍼지다 끝에서 흐려진다. 동시에 여러 명이 써도 되게 풀에서 꺼낸다.
// 고리 색은 고리마다 가진 재질에 넣고, 쉬는 고리는 끄지 않고 땅속에 둔다. 렌더러에 값을 덮거나(MaterialPropertyBlock) 켜고 끄면
// GPU Resident Drawer가 그때마다(색이 바뀌는 매 프레임) 숲 전체의 그리기 목록을 다시 만든다.
// 판정은 서버의 PlayerCleansingWave가 하고, SkillEffects가 RPC로 받은 중심만 넘겨준다.
public class CleansingWaveRingView : MonoBehaviour, ICleansingWaveCasts
{
    private const int SEGMENTS = 96;
    private const float WARM_SECONDS = 0.2f;
    private static readonly int COLOR_ID = Shader.PropertyToID("_Color");

    [Tooltip("정점 색을 쓰는 투명 unlit(Sprites/Default)")]
    [SerializeField] private Material _material;

    private readonly Subject<Vector3> _onCast = new();
    private ObjectPool<MeshRenderer> _pool;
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
        _pool = new ObjectPool<MeshRenderer>(CreateRing, null, _ring => _ring.transform.position = ForestRendererPool.PARKED,
            DestroyRing, false, 2, 4);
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
        _ring.sharedMaterial.SetColor(COLOR_ID, _color);
    }

    /// <summary>로딩 화면 뒤에서 한 번 그려 둔다. 처음 쓰는 순간 만드느라 끊기지 않게 한다(소리·판정 없음).</summary>
    public void Warm(Vector3 _center)
    {
        MeshRenderer _ring = _pool.Get();
        _ring.transform.position = _center;
        Show(_ring, 0.1f);
        DOVirtual.DelayedCall(WARM_SECONDS, () => _pool.Release(_ring)).SetTarget(this);
    }

    private static void DestroyRing(MeshRenderer _ring)
    {
        if (_ring != null)
        {
            Destroy(_ring.sharedMaterial);
            Destroy(_ring.gameObject);
        }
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
        _renderer.sharedMaterial = new Material(_material);
        _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _renderer.receiveShadows = false;
        return _renderer;
    }
}
