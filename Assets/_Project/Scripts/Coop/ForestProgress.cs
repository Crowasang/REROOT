// 강화창 위쪽 "벤 나무 %" 글자. 소수점 4자리(100만 그루면 한 그루 = 0.0001%)라 한 그루만 베어도 숫자가 오른다.
// 내림이라 다 베기 전에는 100%가 뜨지 않는다. 언어와 상관없이 소수점은 "."로 쓴다.
public static class ForestProgress
{
    private const long STEPS_PER_PERCENT = 10_000;

    /// <summary>소수점 한 자리까지 내린 %(숲 지도). 나무가 남아 있으면 100이 되지 않는다.</summary>
    public static float FlooredPercent(long _felled, long _total)
    {
        return _total <= 0 ? 0f : System.Math.Clamp(_felled, 0L, _total) * 1000L / _total / 10f;
    }

    public static string PercentText(long _felled, long _total)
    {
        long _steps = _total <= 0 ? 0 : System.Math.Clamp(_felled, 0L, _total) * 100L * STEPS_PER_PERCENT / _total;
        return $"{_steps / STEPS_PER_PERCENT}.{_steps % STEPS_PER_PERCENT:D4}";
    }
}
