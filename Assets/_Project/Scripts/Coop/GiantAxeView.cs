using DG.Tweening;
using R3;
using UnityEngine;
using UnityEngine.Pool;
using VContainer;

// 길을 여는 도끼 연출(모든 화면). 손에 든 도끼와 같은 모델이 거대하게 솟았다가 한 번 내리찍고, 땅이 앞으로 갈라지며 흙먼지가 인다.
// 쉬는 도끼와 갈라진 자국은 끄지 않고 땅속에 두고, 색은 자국마다 가진 재질에 넣는다(CleansingWaveRingView와 같은 까닭).
// 판정은 서버의 PlayerGiantAxe가 하고, SkillEffects가 RPC로 받은 길만 넘겨준다. 동시에 여러 명이 써도 되게 풀에서 꺼낸다.
public class GiantAxeView : MonoBehaviour, IGiantAxeImpacts
{
    // 도끼 모델 크기(m): 키, 원점에서 자루 끝까지, 자루에서 날 끝까지. 다섯 단계 모델이 거의 같다.
    private const float MODEL_HEIGHT = 1.2f;
    private const float MODEL_BOTTOM = 0.19f;
    private const float MODEL_BLADE = 0.45f;
    // 원점에서 날 한가운데까지(자루 방향)
    private const float MODEL_HEAD = 0.85f;
    // 날이 땅에 박히는 깊이(날 길이의 비율)
    private const float EMBED = 0.3f;
    // AxeSkinView는 모델의 임포트 회전(-90° X)을 지우고 붙인다. 손에서는 소켓이 세워 주지만 여기서는 직접 세운다.
    private static readonly Quaternion MODEL_UPRIGHT = Quaternion.Euler(-90f, 0f, 0f);
    private const int CRACK_SEGMENTS = 60;
    private const int CRACK_SEED = 7;
    private const float CRACK_HEIGHT = 0.06f;
    // 갈라진 자국은 마지막 이 비율 동안 흐려진다.
    private const float CRACK_FADE = 0.5f;
    private const float WARM_SECONDS = 0.2f;
    private static readonly int COLOR_ID = Shader.PropertyToID("_Color");

    [Tooltip("정점 색을 쓰는 투명 unlit(Sprites/Default)")]
    [SerializeField] private Material _crackMaterial;
    [Tooltip("월드 공간 흙먼지. 스스로 내뿜지 않고 갈라짐을 따라 한 알씩 놓는다.")]
    [SerializeField] private ParticleSystem _dust;

    private readonly Subject<GiantAxeLane> _onImpact = new();
    private ObjectPool<Transform> _axes;
    private ObjectPool<MeshRenderer> _cracks;
    private Mesh _crackMesh;
    private IAxeTier _axeTier;
    private AxeSkinSettings _axeSkins;
    private GiantAxeSettings _settings;

    public Observable<GiantAxeLane> OnImpact => _onImpact;

    [Inject]
    public void Construct(IAxeTier _axeTier, AxeSkinSettings _axeSkins, GiantAxeSettings _settings)
    {
        this._axeTier = _axeTier;
        this._axeSkins = _axeSkins;
        this._settings = _settings;
    }

    private void Awake()
    {
        _axes = new ObjectPool<Transform>(CreateAxe, null, _axe => _axe.position = ForestRendererPool.PARKED,
            DestroyAxe, false, 1, 4);
        _cracks = new ObjectPool<MeshRenderer>(CreateCrack, null, _crack => _crack.transform.position = ForestRendererPool.PARKED,
            DestroyCrack, false, 1, 4);
    }

    private void OnDestroy()
    {
        DOTween.Kill(this);
        _axes?.Clear();
        _cracks?.Clear();
        _onImpact.Dispose();
        if (_crackMesh != null)
        {
            Destroy(_crackMesh);
        }
    }

    /// <summary>서버 판정과 같은 시간표로 움직여, 도끼가 박히는 순간부터 나무가 쓰러져 보인다.</summary>
    public void Play(GiantAxeLane _lane)
    {
        Transform _axe = _axes.Get();
        PoseAxe(_axe, _lane, 0f);
        float _stay = _settings.ImpactSeconds + _settings.HoldSeconds + _settings.VanishSeconds;
        DOVirtual.Float(0f, _stay, _stay, _time => PoseAxe(_axe, _lane, _time))
            .SetEase(Ease.Linear)
            .SetTarget(this)
            .OnComplete(() => _axes.Release(_axe));
        DOVirtual.DelayedCall(_settings.ImpactSeconds, () => Impact(_lane), false).SetTarget(this);
    }

    private void PoseAxe(Transform _axe, GiantAxeLane _lane, float _time)
    {
        float _grow = Mathf.Clamp01(_time / (_settings.RaiseSeconds * 0.5f));
        float _left = Mathf.Clamp01((_settings.ImpactSeconds + _settings.HoldSeconds + _settings.VanishSeconds - _time) / _settings.VanishSeconds);
        float _full = GiantAxeRules.AxeLength(_lane.Length, _settings.AxeLengthShare, _settings.MinAxeLength, _settings.MaxAxeLength) / MODEL_HEIGHT;
        float _scale = Mathf.Max(0.001f, _full * Mathf.SmoothStep(0f, 1f, Mathf.Min(_grow, _left)));

        float _pitch = GiantAxeRules.Pitch(_time, _settings.RaiseSeconds, _settings.SlamSeconds, _settings.TopDegrees, _settings.BackDegrees) * Mathf.Deg2Rad;
        // 오른쪽에서 비스듬히 내려와 도끼 옆모습이 보인다. 날은 길 한가운데에 박힌다.
        Vector3 _swing = Quaternion.AngleAxis(-_settings.SideDegrees, Vector3.up) * _lane.Forward;
        Vector3 _handle = _swing * Mathf.Cos(_pitch) + Vector3.up * Mathf.Sin(_pitch);
        Vector3 _blade = _swing * Mathf.Sin(_pitch) - Vector3.up * Mathf.Cos(_pitch);
        Vector3 _reach = _swing * (_full * (MODEL_BOTTOM + MODEL_HEAD));
        Vector3 _pivot = new Vector3(_lane.Origin.x, 0f, _lane.Origin.z)
            + _lane.Forward * (_settings.PivotForward + Vector3.Dot(_reach, _lane.Forward)) - _reach
            + Vector3.up * (_full * MODEL_BLADE * (1f - EMBED));
        // 모델은 자루가 +Y, 날이 -X를 본다.
        _axe.SetPositionAndRotation(_pivot + _handle * (MODEL_BOTTOM * _scale), Quaternion.LookRotation(Vector3.Cross(-_blade, _handle), _handle) * MODEL_UPRIGHT);
        _axe.localScale = Vector3.one * _scale;
    }

    private void Impact(GiantAxeLane _lane)
    {
        MeshRenderer _crack = _cracks.Get();
        Vector3 _start = new(_lane.Origin.x, CRACK_HEIGHT, _lane.Origin.z);
        _crack.transform.SetPositionAndRotation(_start, Quaternion.LookRotation(_lane.Forward, Vector3.up));
        float _shown = 0f;
        DOVirtual.Float(0f, _settings.CrackSeconds, _settings.CrackSeconds, _time =>
            {
                float _front = _lane.Length * Mathf.Clamp01(_time / _settings.ShockSeconds);
                ShowCrack(_crack, _lane, _front, _time / _settings.CrackSeconds);
                EmitDust(_lane, _shown, _front);
                _shown = _front;
            })
            .SetEase(Ease.Linear)
            .SetTarget(this)
            .OnComplete(() => _cracks.Release(_crack));
        _onImpact.OnNext(_lane);
    }

    private void ShowCrack(MeshRenderer _crack, GiantAxeLane _lane, float _front, float _progress)
    {
        _crack.transform.localScale = new Vector3(_lane.Width, 1f, Mathf.Max(0.01f, _front));
        Color _color = _settings.CrackColor;
        _color.a *= Mathf.Clamp01((1f - _progress) / CRACK_FADE);
        _crack.sharedMaterial.SetColor(COLOR_ID, _color);
    }

    /// <summary>로딩 화면 뒤에서 한 번 그려 둔다. 처음 쓰는 순간 모델을 만드느라 끊기지 않게 한다(소리·흔들림·판정 없음).</summary>
    public void Warm(GiantAxeLane _lane)
    {
        Transform _axe = _axes.Get();
        PoseAxe(_axe, _lane, _settings.ImpactSeconds);
        MeshRenderer _crack = _cracks.Get();
        _crack.transform.SetPositionAndRotation(_lane.Origin, Quaternion.LookRotation(_lane.Forward, Vector3.up));
        ShowCrack(_crack, _lane, _lane.Length, 0f);
        EmitDust(_lane, 0f, 1f);
        DOVirtual.DelayedCall(WARM_SECONDS, () =>
        {
            _axes.Release(_axe);
            _cracks.Release(_crack);
        }).SetTarget(this);
    }

    private static void DestroyAxe(Transform _axe)
    {
        if (_axe != null)
        {
            Destroy(_axe.gameObject);
        }
    }

    private static void DestroyCrack(MeshRenderer _crack)
    {
        if (_crack != null)
        {
            Destroy(_crack.sharedMaterial);
            Destroy(_crack.gameObject);
        }
    }

    // 지난 프레임부터 지금까지 갈라진 구간에 흙먼지를 놓는다. 긴 길에서도 개수는 파티클 시스템의 최대 수가 막는다.
    private void EmitDust(GiantAxeLane _lane, float _from, float _to)
    {
        if (_dust == null || _to <= _from)
        {
            return;
        }

        int _count = Mathf.CeilToInt((_to - _from) * _settings.DustPerMeter);
        Vector3 _side = Vector3.Cross(Vector3.up, _lane.Forward);
        ParticleSystem.EmitParams _params = new();
        for (int i = 0; i < _count; i++)
        {
            float _lateral = Random.Range(-0.5f, 0.5f);
            Vector3 _position = _lane.Origin + _lane.Forward * Random.Range(_from, _to) + _side * (_lateral * _lane.Width);
            _position.y = 0.3f;
            _params.position = _position;
            _params.velocity = _side * (_lateral * 5f) + Vector3.up * Random.Range(1.5f, 4f);
            _dust.Emit(_params, 1);
        }
    }

    private Transform CreateAxe()
    {
        GameObject _axe = new("GiantAxe");
        _axe.transform.SetParent(transform, false);
        _axe.AddComponent<AxeSkinView>().Construct(_axeTier, _axeSkins);
        return _axe.transform;
    }

    private MeshRenderer CreateCrack()
    {
        if (_crackMesh == null)
        {
            _crackMesh = GroundCrackMesh.Create(CRACK_SEGMENTS, CRACK_SEED);
        }

        GameObject _object = new("GroundCrack");
        _object.transform.SetParent(transform, false);
        _object.AddComponent<MeshFilter>().sharedMesh = _crackMesh;
        MeshRenderer _renderer = _object.AddComponent<MeshRenderer>();
        _renderer.sharedMaterial = new Material(_crackMaterial);
        _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _renderer.receiveShadows = false;
        return _renderer;
    }
}
