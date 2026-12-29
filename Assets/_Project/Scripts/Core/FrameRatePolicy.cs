using System;

// 프레임 제한 규칙(순수). 제한이 없으면 메뉴 화면도 최대 속도로 그려 CPU·GPU를 다 쓴다.
// 창이 앞에 있으면 설정에서 고른 제한(없으면 모니터 주사율)에 맞추고, 뒤로 가면 낮춘다(호스트는 뒤에서도 계속 돌아야 하므로 멈추지는 않는다).
public static class FrameRatePolicy
{
    public const int BACKGROUND_FPS = 30;
    /// <summary>제한 값: 모니터 주사율까지</summary>
    public const int MONITOR = 0;
    /// <summary>처음 켤 때의 제한. 주사율이 높은 모니터에서도 CPU·GPU를 조금만 쓴다.</summary>
    public const int DEFAULT_LIMIT = 60;
    private const int FALLBACK_FPS = 60;
    // 유니티가 받는 최대 vSyncCount
    private const int MAX_VSYNC = 4;

    /// <summary>주사율이 제한의 배수면 수직 동기화로 맞춘다(프레임 간격이 고르다). 아니면 0 = targetFrameRate로 맞춘다.</summary>
    public static int VSyncCount(bool _focused, double _refreshRate, int _limit)
    {
        if (!_focused)
        {
            return 0;
        }

        int _refresh = Refresh(_refreshRate);
        if (_limit <= MONITOR || _refresh <= _limit + 1)
        {
            return 1;
        }

        int _count = (int)Math.Round((double)_refresh / _limit);
        // 59.94·119.88Hz처럼 조금 모자란 주사율도 배수로 본다.
        return _count <= MAX_VSYNC && Math.Abs(_refresh - _count * _limit) <= _count ? _count : 0;
    }

    /// <summary>프레임 상한. 수직 동기화를 켜 두면 유니티가 이 값을 무시하므로, 드라이버가 수직 동기화를 꺼 둔 PC는 VSyncWatch가 찾아낸다. 창이 뒤에 있으면 BACKGROUND_FPS.</summary>
    public static int TargetFrameRate(bool _focused, double _refreshRate, int _limit)
    {
        if (!_focused)
        {
            return BACKGROUND_FPS;
        }

        int _refresh = Refresh(_refreshRate);
        return _limit <= MONITOR ? _refresh : Math.Min(_refresh, _limit);
    }

    private static int Refresh(double _refreshRate) => _refreshRate >= 1.0 ? (int)Math.Round(_refreshRate) : FALLBACK_FPS;
}
