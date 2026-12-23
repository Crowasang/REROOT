using System;
using R3;
using UnityEngine;
using VContainer.Unity;

// 켤 때, 설정의 프레임 제한이 바뀔 때, 창이 앞·뒤로 바뀔 때 FrameRatePolicy대로 프레임을 제한한다(Root 계층, 씬이 바뀌어도 유지).
// 에디터에서는 하지 않는다: Inspector만 눌러도 게임 창이 뒤로 간 것으로 쳐서 30fps로 떨어진다.
public sealed class FrameRateLimiter : IStartable, IDisposable
{
    private readonly ISettingsService _settings;
    private IDisposable _subscription;

    public FrameRateLimiter(ISettingsService _settings)
    {
        this._settings = _settings;
    }

    public void Start()
    {
        if (Application.isEditor)
        {
            return;
        }

        _subscription = _settings.FrameLimit.Subscribe(_ => Apply(Application.isFocused));
        Application.focusChanged += Apply;
    }

    public void Dispose()
    {
        Application.focusChanged -= Apply;
        _subscription?.Dispose();
    }

    private void Apply(bool _focused)
    {
        double _refreshRate = Screen.currentResolution.refreshRateRatio.value;
        int _limit = _settings.FrameLimit.CurrentValue;
        QualitySettings.vSyncCount = FrameRatePolicy.VSyncCount(_focused, _refreshRate, _limit);
        Application.targetFrameRate = FrameRatePolicy.TargetFrameRate(_focused, _refreshRate, _limit);
    }
}
