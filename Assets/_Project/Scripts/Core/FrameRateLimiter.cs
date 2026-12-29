using System;
using R3;
using UnityEngine;
using VContainer.Unity;

// 켤 때, 설정의 프레임 제한이 바뀔 때, 창이 앞·뒤로 바뀔 때 FrameRatePolicy대로 프레임을 제한한다(Root 계층, 씬이 바뀌어도 유지).
// 수직 동기화로 맞추는 동안은 1초마다 실제 프레임을 재서, 드라이버가 꺼 버려 제한이 안 걸리면(VSyncWatch) targetFrameRate로 바꾼다.
// 에디터에서는 하지 않는다: Inspector만 눌러도 게임 창이 뒤로 간 것으로 쳐서 30fps로 떨어진다.
public sealed class FrameRateLimiter : IStartable, IDisposable
{
    private static readonly TimeSpan CHECK_INTERVAL = TimeSpan.FromSeconds(1);

    private readonly ISettingsService _settings;
    private readonly VSyncWatch _watch = new();
    private readonly CompositeDisposable _disposables = new();
    private int _limit;
    private int _lastFrame;
    private double _lastTime;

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

        _settings.FrameLimit.Subscribe(_ => Apply(Application.isFocused)).AddTo(_disposables);
        Observable.Interval(CHECK_INTERVAL).TakeWhile(_ => !_watch.IsBroken).Subscribe(_ => CheckVSync()).AddTo(_disposables);
        Application.focusChanged += Apply;
    }

    public void Dispose()
    {
        Application.focusChanged -= Apply;
        _disposables.Dispose();
    }

    private void Apply(bool _focused)
    {
        double _refreshRate = Screen.currentResolution.refreshRateRatio.value;
        int _setting = _settings.FrameLimit.CurrentValue;
        _limit = FrameRatePolicy.TargetFrameRate(_focused, _refreshRate, _setting);
        QualitySettings.vSyncCount = _watch.IsBroken ? 0 : FrameRatePolicy.VSyncCount(_focused, _refreshRate, _setting);
        Application.targetFrameRate = _limit;
        _watch.Restart();
        Mark();
    }

    private void CheckVSync()
    {
        if (QualitySettings.vSyncCount > 0
            && _watch.Report(Time.frameCount - _lastFrame, Time.realtimeSinceStartupAsDouble - _lastTime, _limit))
        {
            Debug.Log("[FrameRateLimiter] 수직 동기화가 프레임을 막지 못해 프레임 상한으로 바꾼다.");
            Apply(Application.isFocused);
        }

        Mark();
    }

    private void Mark()
    {
        _lastFrame = Time.frameCount;
        _lastTime = Time.realtimeSinceStartupAsDouble;
    }
}
