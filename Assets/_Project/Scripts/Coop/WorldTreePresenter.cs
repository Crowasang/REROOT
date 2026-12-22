using System;
using R3;
using UnityEngine;
using UnityEngine.Rendering;
using VContainer.Unity;

// 세계수 보이기: 숲이 깔릴 때마다 숲 북쪽 너머에 세우고, 정화 셰이더 복제본을 끼워 숲과 같이 물들인다.
// 멀리서도 보이게 안개는 덜 받고(_PurifyFogScale), 그림자는 드리우지 않는다. 숲을 다 베면(Cleared) 보라 안개와 그 속 보이지 않는 벽을 걷는다.
// 세계수까지 벤 뒤(Ended)에는 모델이 없다. 쓰러지는 모습과 치우는 순간은 심기 연출(EndingCinematicPresenter)이 맡는다.
public sealed class WorldTreePresenter : IStartable, IDisposable
{
    private static readonly int FOG_SCALE_ID = Shader.PropertyToID("_PurifyFogScale");
    private static readonly int MIST_COLOR_ID = Shader.PropertyToID("_Color");
    private static readonly int MIST_FOG_SCALE_ID = Shader.PropertyToID("_FogScale");
    private static readonly int MIST_EDGE_SOFTNESS_ID = Shader.PropertyToID("_EdgeSoftness");
    private static readonly int STRENGTH_ID = Shader.PropertyToID("_PurifyStrength");

    private readonly IForest _forest;
    private readonly ICoopRun _run;
    private readonly WorldTreeSettings _settings;
    private readonly PurifySettings _purifySettings;
    private readonly PurifyMaterials _materials;
    private readonly WorldTreeView _view;
    private readonly CompositeDisposable _disposables = new();

    public WorldTreePresenter(IForest _forest, ICoopRun _run, WorldTreeSettings _settings, PurifySettings _purifySettings, PurifyMaterials _materials, WorldTreeView _view)
    {
        this._forest = _forest;
        this._run = _run;
        this._settings = _settings;
        this._purifySettings = _purifySettings;
        this._materials = _materials;
        this._view = _view;
    }

    public void Start()
    {
        if (_view == null)
        {
            return;
        }

        PaintModel();
        PaintZone();
        PaintMist();
        Place();
        _forest.OnSpawned.Subscribe(_ => Place()).AddTo(_disposables);
        _run.State.Subscribe(ApplyState).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    private void Place()
    {
        if (_forest.Grid == null)
        {
            return;
        }

        _view.Place(WorldTreeMath.PositionFor(_forest.Grid.Area, _settings.MistRadius), _settings.Height, _settings.MistRadius, _settings.SinkDepth);
        _view.PlaceBeam(_settings.BeamRadius, _settings.BeamHeight);
    }

    // 숲을 다 베기 전에는 짙은 보라 안개와 그 속 보이지 않는 벽이 막는다. 다 베면(Cleared) 둘 다 걷힌다.
    private void ApplyState(CoopRunState _state)
    {
        bool _isCleared = CoopRunStates.IsForestCleared(_state);
        _view.SetMistVisible(!_isCleared);
        _view.SetPassable(_isCleared);
        _view.SetMarkVisible(_state == CoopRunState.Cleared);
        if (_state == CoopRunState.Planting)
        {
            // 막 쓰러지는 중: 심기 연출이 시간표에 맞춰 넘어뜨리고 치운다.
            return;
        }

        _view.SetFallAngle(0f);
        _view.SetModelVisible(_state != CoopRunState.Ended);
    }

    // 정화 복제본으로 바꾸고 안개를 덜 받게 한다. 세계수 재질은 세계수만 써서 복제본 값을 바꿔도 숲 나무에 번지지 않는다.
    private void PaintModel()
    {
        _materials.Apply(_view.ModelRoot.gameObject);
        foreach (Renderer _renderer in _view.ModelRenderers)
        {
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            foreach (Material _material in _renderer.sharedMaterials)
            {
                if (_material != null && _material.shader == _purifySettings.Shader)
                {
                    _material.SetFloat(FOG_SCALE_ID, _settings.FogScale);
                }
            }
        }
    }

    // 세계수 땅은 숲 바닥처럼 정화 복제본으로 물들이고 같은 세기(바닥 세기)로 진하게 한다.
    private void PaintZone()
    {
        if (_view.ZoneRoot == null)
        {
            return;
        }

        _materials.Apply(_view.ZoneRoot.gameObject);
        foreach (Renderer _renderer in _view.ZoneRoot.GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material _material in _renderer.sharedMaterials)
            {
                if (_material != null && _material.shader == _purifySettings.Shader)
                {
                    _material.SetFloat(STRENGTH_ID, _purifySettings.FloorStrength);
                }
            }
        }
    }

    // 안개 재질 에셋은 그대로 두고 렌더러마다 값만 준다(덩어리 몇 개뿐이라 부담 없음).
    private void PaintMist()
    {
        MaterialPropertyBlock _block = new();
        _block.SetColor(MIST_COLOR_ID, _settings.MistColor);
        _block.SetFloat(MIST_FOG_SCALE_ID, _settings.FogScale);
        foreach (Renderer _renderer in _view.MistRenderers)
        {
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.SetPropertyBlock(_block);
        }

        // 빛기둥: 시작 자리에서도 숲 위로 보이게 밝은 보라(블룸)로, 안개를 거의 받지 않는다.
        MaterialPropertyBlock _beamBlock = new();
        _beamBlock.SetColor(MIST_COLOR_ID, _settings.BeamColor);
        _beamBlock.SetFloat(MIST_FOG_SCALE_ID, _settings.BeamFogScale);
        _beamBlock.SetFloat(MIST_EDGE_SOFTNESS_ID, _settings.BeamEdgeSoftness);
        foreach (Renderer _renderer in _view.BeamRenderers)
        {
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.SetPropertyBlock(_beamBlock);
        }
    }
}
