// 막판 몰아치기: 세션 마지막 몇 초 동안만 켜지는 보너스(Second Wind, Final Harvest). 순수 계산.
public static class Finale
{
    /// <summary>세션이 진행 중이고(남은 시간 > 0) 남은 시간이 window초 이하면 true.</summary>
    public static bool IsActive(float _remaining, float _window)
    {
        return _remaining > 0f && _remaining <= _window;
    }

    /// <summary>켜져 있으면 1 + bonus, 아니면 1.</summary>
    public static float Multiplier(bool _isActive, float _bonus)
    {
        return _isActive ? 1f + _bonus : 1f;
    }
}
