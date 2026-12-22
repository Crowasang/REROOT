using System;

// 프레임 제한 규칙(순수). 제한이 없으면 메뉴 화면도 최대 속도로 그려 CPU·GPU를 다 쓴다.
// 창이 앞에 있으면 모니터 주사율에 맞추고(수직 동기화), 뒤로 가면 낮춘다(호스트는 뒤에서도 계속 돌아야 하므로 멈추지는 않는다).
public static class FrameRatePolicy
{
    public const int BACKGROUND_FPS = 30;
    private const int FALLBACK_FPS = 60;

    public static int VSyncCount(bool _focused)
    {
        return _focused ? 1 : 0;
    }

    /// <summary>수직 동기화가 드라이버에서 꺼져 있을 때를 위한 상한. 창이 뒤에 있으면 BACKGROUND_FPS.</summary>
    public static int TargetFrameRate(bool _focused, double _refreshRate)
    {
        if (!_focused)
            return BACKGROUND_FPS;
        return _refreshRate >= 1.0 ? (int)Math.Round(_refreshRate) : FALLBACK_FPS;
    }
}
