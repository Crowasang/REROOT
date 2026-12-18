using DG.Tweening;
using UnityEngine;
using UnityEngine.Pool;

// 번개 연출(모든 화면). 하늘에서 떨어지는 줄기와 옆 나무로 튀는 줄기를 풀에서 꺼낸 LineRenderer로 그리고, 섬광 빛을 한 번 켠다(섬광은 FlashLimiter로 최소 간격을 둔다).
// 판정은 서버의 LightningSkill이 하고, SkillEffects가 RPC로 받은 자리만 넘겨준다.
public class LightningBoltView : MonoBehaviour
{
    // 옆 나무로 튀는 번개를 나무 몸통 높이에 그린다.
    private const float CHAIN_HEIGHT = 1.6f;

    [Header("번개 줄기")]
    [Tooltip("번개 줄기 머티리얼(Sprites/Default 같은 정점 색을 쓰는 unlit)")]
    [SerializeField] private Material _boltMaterial;
    [SerializeField] private Color _boltColor = new(0.8f, 0.92f, 1f, 1f);
    [Tooltip("번개가 시작되는 높이(맞는 나무 위)")]
    [SerializeField, Min(1f)] private float _boltHeight = 9f;
    [SerializeField, Min(0.01f)] private float _boltWidth = 0.18f;
    [Tooltip("줄기를 몇 마디로 꺾을지")]
    [SerializeField, Range(2, 20)] private int _boltSegments = 9;
    [Tooltip("마디가 옆으로 흔들리는 최대 거리")]
    [SerializeField, Min(0f)] private float _boltJitter = 0.45f;
    [Tooltip("줄기가 보였다 사라지는 시간(초)")]
    [SerializeField, Min(0.05f)] private float _boltLifetime = 0.28f;
    [Tooltip("줄기가 밝아지는 시간(초). 0이면 확 켜져 번쩍인다. 눈부심을 줄이려고 짧게 밝아지게 한다.")]
    [SerializeField, Min(0f)] private float _boltFadeIn = 0.08f;
    [Tooltip("줄기 둘레에 겹치는 넓은 빛 줄기 굵기(줄기 굵기의 배수). 멀리서도 번개가 보이게 한다.")]
    [SerializeField, Min(1f)] private float _glowWidthScale = 4f;
    [Tooltip("넓은 빛 줄기의 진하기(0~1)")]
    [SerializeField, Range(0f, 1f)] private float _glowAlpha = 0.3f;

    [Header("섬광")]
    [SerializeField] private Color _flashColor = new(0.7f, 0.85f, 1f, 1f);
    [SerializeField, Min(0f)] private float _flashIntensity = 8f;
    [SerializeField, Min(0.5f)] private float _flashRange = 7f;
    [Tooltip("섬광을 다시 켜기까지 최소 간격(초). 광과민성 기준(1초 3번 넘게)을 넘지 않게 한다. 번개 줄기는 매번 그린다.")]
    [SerializeField, Min(0f)] private float _minFlashInterval = 0.5f;

    private ObjectPool<LineRenderer> _boltPool;
    private Light _flash;
    private FlashLimiter _flashLimiter;

    private void Awake()
    {
        _boltPool = new ObjectPool<LineRenderer>(CreateBolt, _bolt => _bolt.gameObject.SetActive(true), ReleaseBolt, DestroyBolt);
        _flash = CreateFlash();
        _flashLimiter = new FlashLimiter(_minFlashInterval);
    }

    private void OnDestroy()
    {
        _boltPool?.Clear();
    }

    /// <summary>strikes는 맞은 나무 밑동, chainFrom/chainTo는 튄 번개의 시작·끝 밑동(같은 길이).</summary>
    public void Play(Vector3[] _strikes, Vector3[] _chainFrom, Vector3[] _chainTo)
    {
        if (_strikes == null || _strikes.Length == 0)
        {
            return;
        }

        foreach (Vector3 _ground in _strikes)
        {
            ShowBolt(_ground + Vector3.up * _boltHeight, _ground);
        }

        if (_flashLimiter.TryFlash(Time.time))
        {
            Flash(_strikes[0]);
        }

        int _chainCount = Mathf.Min(_chainFrom?.Length ?? 0, _chainTo?.Length ?? 0);
        for (int i = 0; i < _chainCount; i++)
        {
            ShowBolt(_chainFrom[i] + Vector3.up * CHAIN_HEIGHT, _chainTo[i] + Vector3.up * CHAIN_HEIGHT * 0.5f);
        }
    }

    // 시작점에서 끝점까지 지그재그로 꺾인 줄기를 그리고, 가늘어지며 사라진 뒤 풀로 돌려보낸다.
    // 같은 꺾임으로 가는 심(밝음)과 넓은 빛(옅음) 두 줄을 겹쳐 멀리서도 번개가 보이게 한다.
    private void ShowBolt(Vector3 _start, Vector3 _end)
    {
        LineRenderer _core = _boltPool.Get();
        LineRenderer _glow = _boltPool.Get();
        _core.positionCount = _boltSegments + 1;
        _glow.positionCount = _boltSegments + 1;
        for (int i = 0; i <= _boltSegments; i++)
        {
            float _t = (float)i / _boltSegments;
            Vector3 _point = Vector3.Lerp(_start, _end, _t);
            if (i > 0 && i < _boltSegments)
            {
                _point += Random.insideUnitSphere * _boltJitter;
            }

            _core.SetPosition(i, _point);
            _glow.SetPosition(i, _point);
        }

        FadeOut(_core, 1f, 1f);
        FadeOut(_glow, _glowWidthScale, _glowAlpha);
    }

    // 짧게 밝아졌다가(확 켜지지 않게) 가늘어지며 사라진다.
    private void FadeOut(LineRenderer _bolt, float _widthScale, float _alphaScale)
    {
        SetBoltFade(_bolt, 0f, _widthScale, _alphaScale);
        DOTween.Sequence()
            .Append(DOVirtual.Float(0f, 1f, _boltFadeIn, _alpha => SetBoltFade(_bolt, _alpha, _widthScale, _alphaScale)).SetEase(Ease.OutQuad))
            .Append(DOVirtual.Float(1f, 0f, _boltLifetime, _alpha => SetBoltFade(_bolt, _alpha, _widthScale, _alphaScale)).SetEase(Ease.InQuad))
            .SetLink(gameObject)
            .OnComplete(() => _boltPool.Release(_bolt));
    }

    private void SetBoltFade(LineRenderer _bolt, float _alpha, float _widthScale, float _alphaScale)
    {
        Color _color = _boltColor;
        _color.a *= _alpha * _alphaScale;
        _bolt.startColor = _color;
        _bolt.endColor = _color;
        _bolt.widthMultiplier = _boltWidth * _widthScale * Mathf.Lerp(0.3f, 1f, _alpha);
    }

    private void Flash(Vector3 _ground)
    {
        _flash.transform.position = _ground + Vector3.up * 2f;
        _flash.DOKill();
        _flash.intensity = _flashIntensity;
        _flash.DOIntensity(0f, _boltLifetime * 1.5f).SetLink(gameObject);
    }

    private LineRenderer CreateBolt()
    {
        var _object = new GameObject("LightningBolt");
        _object.transform.SetParent(transform, false);
        var _bolt = _object.AddComponent<LineRenderer>();
        _bolt.sharedMaterial = _boltMaterial;
        _bolt.useWorldSpace = true;
        _bolt.numCapVertices = 2;
        _bolt.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _bolt.receiveShadows = false;
        return _bolt;
    }

    private static void ReleaseBolt(LineRenderer _bolt)
    {
        if (_bolt != null)
        {
            _bolt.gameObject.SetActive(false);
        }
    }

    private static void DestroyBolt(LineRenderer _bolt)
    {
        if (_bolt != null)
        {
            Destroy(_bolt.gameObject);
        }
    }

    private Light CreateFlash()
    {
        var _object = new GameObject("LightningFlash");
        _object.transform.SetParent(transform, false);
        var _light = _object.AddComponent<Light>();
        _light.type = LightType.Point;
        _light.color = _flashColor;
        _light.range = _flashRange;
        _light.intensity = 0f;
        _light.shadows = LightShadows.None;
        return _light;
    }
}
