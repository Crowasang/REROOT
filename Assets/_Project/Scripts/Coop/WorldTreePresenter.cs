using System;
using R3;
using UnityEngine;
using UnityEngine.Rendering;
using VContainer.Unity;

// 세계수 보이기: 숲이 깔릴 때마다 숲 북쪽 너머에 세우고, 정화 셰이더 복제본을 끼워 숲과 같이 물들인다.
// 멀리서도 보이게 안개는 덜 받고(_PurifyFogScale), 그림자는 드리우지 않는다. 엔딩 뒤에는 보라 안개를 숨긴다.
public sealed class WorldTreePresenter : IStartable, IDisposable
{
    private static readonly int FOG_SCALE_ID = Shader.PropertyToID("_PurifyFogScale");
    private static readonly int MIST_COLOR_ID = Shader.PropertyToID("_Color");
    private static readonly int MIST_FOG_SCALE_ID = Shader.PropertyToID("_FogScale");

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
        PaintMist();
        Place();
        _forest.OnSpawned.Subscribe(_ => Place()).AddTo(_disposables);
        _run.State.Subscribe(_state => _view.SetMistVisible(_state == CoopRunState.Playing || _state == CoopRunState.Rerooting)).AddTo(_disposables);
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

        _view.Place(WorldTreeMath.PositionFor(_forest.Grid.Area, _settings.MistRadius), _settings.Height, _settings.MistRadius);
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
    }
}
