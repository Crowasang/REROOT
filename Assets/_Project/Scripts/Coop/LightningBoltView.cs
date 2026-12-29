using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Pool;

// 번개 연출(모든 화면). 하늘에서 떨어지는 줄기와 옆 나무로 튀는 줄기를 풀에서 꺼낸 LineRenderer로 그리고, 섬광 빛을 한 번 켠다(섬광은 FlashLimiter로 최소 간격을 둔다).
// 판정은 서버의 LightningSkill이 하고, SkillEffects가 RPC로 받은 자리만 넘겨준다.
public class LightningBoltView : MonoBehaviour
{
    // 옆 나무로 튀는 번개를 나무 몸통 높이에 그린다.
    private const float CHAIN_HEIGHT = 1.6f;
    private const int CHAIN_SEGMENTS = 4;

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

    [Tooltip("미리 만들어 두는 줄기 수. 처음 번개가 칠 때 한꺼번에 만드느라 끊기지 않게 한다.")]
    [SerializeField, Min(0)] private int _prewarmBolts = 80;

    [Header("섬광")]
    [SerializeField] private Color _flashColor = new(0.7f, 0.85f, 1f, 1f);
    [SerializeField, Min(0f)] private float _flashIntensity = 8f;
    [SerializeField, Min(0.5f)] private float _flashRange = 7f;
    [Tooltip("섬광을 다시 켜기까지 최소 간격(초). 광과민성 기준(1초 3번 넘게)을 넘지 않게 한다. 번개 줄기는 매번 그린다.")]
    [SerializeField, Min(0f)] private float _minFlashInterval = 0.5f;

    private ObjectPool<LineRenderer> _boltPool;
    private Light _flash;
    private FlashLimiter _flashLimiter;
    // 줄기 하나를 그릴 점을 담아 두고 다시 쓴다.
    private Vector3[] _points;

    private void Awake()
    {
        _boltPool = new ObjectPool<LineRenderer>(CreateBolt, _bolt => _bolt.gameObject.SetActive(true), ReleaseBolt, DestroyBolt);
        _flash = CreateFlash();
        _flashLimiter = new FlashLimiter(_minFlashInterval);
        _points = new Vector3[Mathf.Max(_boltSegments, CHAIN_SEGMENTS) + 1];
        Prewarm();
    }

    private void Prewarm()
    {
        List<LineRenderer> _bolts = ListPool<LineRenderer>.Get();
        for (int i = 0; i < _prewarmBolts; i++)
        {
            _bolts.Add(_boltPool.Get());
        }

        ReleaseAll(_bolts);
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

        List<LineRenderer> _cores = ListPool<LineRenderer>.Get();
        List<LineRenderer> _glows = ListPool<LineRenderer>.Get();
        foreach (Vector3 _ground in _strikes)
        {
            FillPoints(_ground + Vector3.up * _boltHeight, _ground, _boltSegments);
            _cores.Add(ShowBolt(_boltSegments));
            // 같은 꺾임에 넓은 빛(옅음)을 겹쳐 멀리서도 번개가 보이게 한다.
            _glows.Add(ShowBolt(_boltSegments));
        }

        if (_flashLimiter.TryFlash(Time.time))
        {
            Flash(_strikes[0]);
        }

        // 옆으로 튀는 짧은 줄기는 마디를 줄이고 빛 줄기를 겹치지 않는다(한 번에 수십 줄기라 그리는 값이 크다).
        int _chainCount = Mathf.Min(_chainFrom?.Length ?? 0, _chainTo?.Length ?? 0);
        for (int i = 0; i < _chainCount; i++)
        {
            FillPoints(_chainFrom[i] + Vector3.up * CHAIN_HEIGHT, _chainTo[i] + Vector3.up * CHAIN_HEIGHT * 0.5f, CHAIN_SEGMENTS);
            _cores.Add(ShowBolt(CHAIN_SEGMENTS));
        }

        FadeOut(_cores, _glows);
    }

    // 시작점에서 끝점까지 지그재그로 꺾인 점을 _points에 담는다.
    private void FillPoints(Vector3 _start, Vector3 _end, int _segments)
    {
        for (int i = 0; i <= _segments; i++)
        {
            Vector3 _point = Vector3.Lerp(_start, _end, (float)i / _segments);
            if (i > 0 && i < _segments)
            {
                _point += Random.insideUnitSphere * _boltJitter;
            }

            _points[i] = _point;
        }
    }

    private LineRenderer ShowBolt(int _segments)
    {
        LineRenderer _bolt = _boltPool.Get();
        _bolt.positionCount = _segments + 1;
        _bolt.SetPositions(_points);
        return _bolt;
    }

    // 짧게 밝아졌다가(확 켜지지 않게) 가늘어지며 사라진 뒤 풀로 돌려보낸다. 한 번에 친 줄기는 트윈 하나로 같이 움직인다.
    private void FadeOut(List<LineRenderer> _cores, List<LineRenderer> _glows)
    {
        SetFade(_cores, _glows, 0f);
        DOTween.Sequence()
            .Append(DOVirtual.Float(0f, 1f, _boltFadeIn, _alpha => SetFade(_cores, _glows, _alpha)).SetEase(Ease.OutQuad))
            .Append(DOVirtual.Float(1f, 0f, _boltLifetime, _alpha => SetFade(_cores, _glows, _alpha)).SetEase(Ease.InQuad))
            .SetLink(gameObject)
            .OnComplete(() =>
            {
                ReleaseAll(_cores);
                ReleaseAll(_glows);
            });
    }

    private void SetFade(List<LineRenderer> _cores, List<LineRenderer> _glows, float _alpha)
    {
        foreach (LineRenderer _core in _cores)
        {
            SetBoltFade(_core, _alpha, 1f, 1f);
        }

        foreach (LineRenderer _glow in _glows)
        {
            SetBoltFade(_glow, _alpha, _glowWidthScale, _glowAlpha);
        }
    }

    private void ReleaseAll(List<LineRenderer> _bolts)
    {
        foreach (LineRenderer _bolt in _bolts)
        {
            _boltPool.Release(_bolt);
        }

        ListPool<LineRenderer>.Release(_bolts);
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
