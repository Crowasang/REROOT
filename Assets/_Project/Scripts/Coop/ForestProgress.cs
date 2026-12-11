// 강화창 위쪽 "벤 나무 %" 계산. 내림이라 다 베기 전에는 100%가 뜨지 않는다.
public static class ForestProgress
{
    public static int Percent(long _felled, long _total)
    {
        if (_total <= 0)
        {
            return 0;
        }

        return (int)(System.Math.Clamp(_felled, 0L, _total) * 100L / _total);
    }
}
