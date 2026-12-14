using System;
using R3;
using UnityEngine;
using VContainer.Unity;

/// <summary>
/// 숲 정화 셰이더 값을 갱신한다. 벤 나무 비율만큼 숲·바닥이 연두로 돌아오고 안개도 보라빛이 걷힌다.
/// 엔딩 뒤(세이브를 다시 열어도)는 숲 전체가 정화돼 보인다. 모든 컴퓨터가 같은 숲 상태로 같은 값을 계산한다.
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

    private readonly IForest _forest;
    private readonly ICoopRun _run;
    private readonly PurifySettings _settings;
    private readonly PurifyMaterials _materials;
    private readonly Renderer _floor;
    private readonly CompositeDisposable _disposables = new();

    private Color _cleanFogColor;
    private float _ringRadius;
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
        _isStarted = true;

        Shader.SetGlobalColor(COLOR_ID, _settings.CorruptColor);
        Shader.SetGlobalFloat(NEAR_ID, _settings.NearCorruption);
        Shader.SetGlobalFloat(FAR_ID, _settings.FarDistance);
        Shader.SetGlobalFloat(RING_EDGE_ID, _settings.RingEdge);

        _forest.OnSpawned.Subscribe(_ => Refresh()).AddTo(_disposables);
        _forest.OnTreeFelled.Subscribe(_ => Refresh()).AddTo(_disposables);
        _run.State.Subscribe(_ => Refresh()).AddTo(_disposables);
    }

    /// <summary>엔딩 초록 물결 반지름(m). 0이면 물결 없음. 엔딩 연출(PR 3)이 쓴다.</summary>
    public void SetRingRadius(float _radius)
    {
        _ringRadius = Mathf.Max(0f, _radius);
        Refresh();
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
        RenderSettings.fogColor = _isEnded ? _cleanFogColor : Color.Lerp(_settings.CorruptFogColor, _cleanFogColor, _fogClean);
    }

    public void Dispose()
    {
        _disposables.Dispose();
        if (_isStarted)
        {
            RenderSettings.fogColor = _cleanFogColor;
        }
    }
}
