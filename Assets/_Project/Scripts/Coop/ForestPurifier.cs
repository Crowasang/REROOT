using System;
using R3;
using UnityEngine;
using VContainer.Unity;

/// <summary>
/// 숲 정화 셰이더 값을 갱신한다. 벤 나무 비율만큼 숲·바닥이 연두로 돌아오고 안개도 보라빛이 걷힌다.
/// 하늘도 안개와 같은 정도로 탁한 보라에서 맑은 하늘로 돌아온다. 엔딩 뒤(세이브를 다시 열어도)는 숲 전체가 정화돼 보인다. 모든 컴퓨터가 같은 숲 상태로 같은 값을 계산한다.
/// </summary>
public sealed class ForestPurifier : IStartable, IDisposable
{
    private static readonly int CENTER_ID = Shader.PropertyToID("_PurifyCenter");
    private static readonly int PURITY_ID = Shader.PropertyToID("_PurifyPurity");
    private static readonly int RING_RADIUS_ID = Shader.PropertyToID("_PurifyRingRadius");
    private static readonly int RING_EDGE_ID = Shader.PropertyToID("_PurifyRingEdge");
    private static readonly int NEAR_ID = Shader.PropertyToID("_PurifyNear");
    private static readonly int FAR_ID = Shader.PropertyToID("_PurifyFar");
    private static readonly int COLOR_ID = Shader.PropertyToID("_PurifyColor");
    private static readonly int STRENGTH_ID = Shader.PropertyToID("_PurifyStrength");
    private static readonly int SKY_TINT_ID = Shader.PropertyToID("_SkyTint");
    private static readonly int SKY_GROUND_ID = Shader.PropertyToID("_GroundColor");
    private static readonly int SKY_EXPOSURE_ID = Shader.PropertyToID("_Exposure");
    private static readonly int SKY_THICKNESS_ID = Shader.PropertyToID("_AtmosphereThickness");

    private readonly IForest _forest;
    private readonly ICoopRun _run;
    private readonly PurifySettings _settings;
    private readonly PurifyMaterials _materials;
    private readonly Renderer _floor;
    private readonly CompositeDisposable _disposables = new();

    private Color _cleanFogColor;
    // 씬 하늘 재질(에셋)과 그 값 = 완전히 정화된 하늘. 실행 중에는 복제본만 바꾼다.
    private Material _cleanSky;
    private Material _sky;
    private Color _cleanSkyTint;
    private Color _cleanSkyGround;
    private float _cleanSkyExposure;
    private float _cleanSkyThickness;
    private float _ringRadius;
    // 엔딩 물결 진행(0~1): 안개·하늘이 지금 정도에서 맑은 상태까지 이만큼 더 걷힌다.
    private float _ringClean;
    private bool _isStarted;

    public ForestPurifier(IForest _forest, ICoopRun _run, PurifySettings _settings, PurifyMaterials _materials, Renderer _floor)
    {
        this._forest = _forest;
        this._run = _run;
        this._settings = _settings;
        this._materials = _materials;
        this._floor = _floor;
    }

    public void Start()
    {
        if (_floor != null)
        {
            _materials.Apply(_floor.gameObject);
            // 바닥은 더 진하게. 정화 복제본에만 넣는다(원본 재질은 건드리지 않는다).
            foreach (Material _material in _floor.sharedMaterials)
            {
                if (_material != null && _material.shader == _settings.Shader)
                {
                    _material.SetFloat(STRENGTH_ID, _settings.FloorStrength);
                }
            }
        }

        // 씬에 정해 둔 안개색 = 완전히 정화된 숲의 안개색
        _cleanFogColor = RenderSettings.fogColor;
        StartSky();
        _isStarted = true;

        Shader.SetGlobalColor(COLOR_ID, _settings.CorruptColor);
        Shader.SetGlobalFloat(NEAR_ID, _settings.NearCorruption);
        Shader.SetGlobalFloat(FAR_ID, _settings.FarDistance);
        Shader.SetGlobalFloat(RING_EDGE_ID, _settings.RingEdge);

        _forest.OnSpawned.Subscribe(_ => Refresh()).AddTo(_disposables);
        // 한꺼번에 수십 그루가 쓰러져도 첫 그루와 그 프레임의 마지막에만 갱신한다.
        _forest.OnTreeFelled.ThrottleFirstLastFrame(1).Subscribe(_ => Refresh()).AddTo(_disposables);
        _run.State.Subscribe(_ => Refresh()).AddTo(_disposables);
    }

    /// <summary>엔딩 초록 물결. _radius: 반지름(m, 0이면 물결 없음), _clean: 진행(0~1)만큼 안개·하늘도 맑은 쪽으로 더 걷힌다.
    /// 심기 연출(EndingCinematicPresenter)이 쓴다. 엔딩(Ended) 뒤에는 이 값과 상관없이 다 맑다.</summary>
    public void SetRing(float _radius, float _clean)
    {
        _ringRadius = Mathf.Max(0f, _radius);
        _ringClean = Mathf.Clamp01(_clean);
        // 시작 전(맑은 안개색을 아직 안 읽음)에는 값만 두고 Start가 그린다.
        if (_isStarted)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        bool _isEnded = _run.State.CurrentValue == CoopRunState.Ended;
        Vector3 _center = _forest.Grid != null ? _forest.Grid.Area.center : Vector3.zero;
        float _purity = PurifyMath.Purity(_forest.FelledCount, _forest.TreeCount, _settings.MaxPurity);

        Shader.SetGlobalVector(CENTER_ID, new Vector4(_center.x, 0f, _center.z, 0f));
        Shader.SetGlobalFloat(PURITY_ID, _purity);
        Shader.SetGlobalFloat(RING_RADIUS_ID, _isEnded ? PurifyMath.FULL_RING : _ringRadius);

        // 다 베어도 안개는 절반만 걷힌다. 나머지는 엔딩 정화가 걷는다.
        float _fogClean = _settings.MaxPurity > 0f ? _purity / _settings.MaxPurity * 0.5f : 0f;
        float _clean = _isEnded ? 1f : Mathf.Lerp(_fogClean, 1f, _ringClean);
        RenderSettings.fogColor = Color.Lerp(_settings.CorruptFogColor, _cleanFogColor, _clean);
        RefreshSky(_clean);
    }

    public void Dispose()
    {
        _disposables.Dispose();
        if (_isStarted)
        {
            RenderSettings.fogColor = _cleanFogColor;
            StopSky();
        }
    }

    // 하늘(Skybox/Procedural)을 복제본으로 바꿔 끼운다. 하늘이 없거나 값이 없는 셰이더면 하늘은 건드리지 않는다.
    private void StartSky()
    {
        _cleanSky = RenderSettings.skybox;
        if (_cleanSky == null || !_cleanSky.HasProperty(SKY_TINT_ID))
        {
            _cleanSky = null;
            return;
        }

        _cleanSkyTint = _cleanSky.GetColor(SKY_TINT_ID);
        _cleanSkyGround = _cleanSky.GetColor(SKY_GROUND_ID);
        _cleanSkyExposure = _cleanSky.GetFloat(SKY_EXPOSURE_ID);
        _cleanSkyThickness = _cleanSky.GetFloat(SKY_THICKNESS_ID);
        _sky = new Material(_cleanSky) { name = _cleanSky.name + " (Purify)" };
        RenderSettings.skybox = _sky;
    }

    // _clean: 0 = 탁한 보라 하늘, 1 = 씬에 정해 둔 맑은 하늘. 안개와 같은 정도로 맑아진다.
    private void RefreshSky(float _clean)
    {
        if (_sky == null)
        {
            return;
        }

        _sky.SetColor(SKY_TINT_ID, Color.Lerp(_settings.CorruptSkyTint, _cleanSkyTint, _clean));
        _sky.SetColor(SKY_GROUND_ID, Color.Lerp(_settings.CorruptSkyGround, _cleanSkyGround, _clean));
        _sky.SetFloat(SKY_EXPOSURE_ID, Mathf.Lerp(_settings.CorruptSkyExposure, _cleanSkyExposure, _clean));
        _sky.SetFloat(SKY_THICKNESS_ID, Mathf.Lerp(_settings.CorruptSkyThickness, _cleanSkyThickness, _clean));
    }

    private void StopSky()
    {
        if (_sky == null)
        {
            return;
        }

        RenderSettings.skybox = _cleanSky;
        if (Application.isPlaying)
        {
            UnityEngine.Object.Destroy(_sky);
        }
        else
        {
            UnityEngine.Object.DestroyImmediate(_sky);
        }

        _sky = null;
    }
}
