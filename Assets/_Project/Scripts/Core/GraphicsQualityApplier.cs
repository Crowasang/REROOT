using System;
using R3;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VContainer.Unity;

// 설정의 그래픽 품질을 렌더 파이프라인에 넣는다(Root 계층, 값은 GraphicsQualityPolicy).
// 에디터에서는 하지 않는다: 실행 중에 바꾼 값이 렌더 파이프라인 에셋 파일에 남는다.
public sealed class GraphicsQualityApplier : IStartable, IDisposable
{
    private readonly ISettingsService _settings;
    private IDisposable _subscription;

    public GraphicsQualityApplier(ISettingsService _settings)
    {
        this._settings = _settings;
    }

    public void Start()
    {
        if (Application.isEditor || UniversalRenderPipeline.asset == null)
        {
            return;
        }

        UniversalRenderPipelineAsset _asset = UniversalRenderPipeline.asset;
        float _scale = _asset.renderScale;
        float _shadowDistance = _asset.shadowDistance;
        int _cascades = _asset.shadowCascadeCount;
        int _msaa = _asset.msaaSampleCount;
        _subscription = _settings.Quality.Subscribe(_quality =>
        {
            _asset.renderScale = GraphicsQualityPolicy.RenderScale(_quality, _scale, Screen.height);
            _asset.shadowDistance = GraphicsQualityPolicy.ShadowDistance(_quality, _shadowDistance);
            _asset.shadowCascadeCount = GraphicsQualityPolicy.ShadowCascades(_quality, _cascades);
            _asset.msaaSampleCount = GraphicsQualityPolicy.Msaa(_quality, _msaa);
        });
    }

    public void Dispose()
    {
        _subscription?.Dispose();
    }
}
