using System;
using UnityEngine;
using VContainer.Unity;

// 켤 때와 창이 앞·뒤로 바뀔 때 FrameRatePolicy대로 프레임을 제한한다(Root 계층, 씬이 바뀌어도 유지).
// 에디터에서는 하지 않는다: Inspector만 눌러도 게임 창이 뒤로 간 것으로 쳐서 30fps로 떨어진다.
public sealed class FrameRateLimiter : IStartable, IDisposable
{
    public void Start()
    {
        if (Application.isEditor)
        {
            return;
        }

        Apply(Application.isFocused);
        Application.focusChanged += Apply;
    }

    public void Dispose()
    {
        Application.focusChanged -= Apply;
    }

    private static void Apply(bool _focused)
    {
        QualitySettings.vSyncCount = FrameRatePolicy.VSyncCount(_focused);
        Application.targetFrameRate = FrameRatePolicy.TargetFrameRate(_focused, Screen.currentResolution.refreshRateRatio.value);
    }
}
