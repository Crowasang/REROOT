using System;

// 순간이동 칸 덮개 계산(순수). 쿨타임 중 남은 비율: 1이면 다 어둡고, 0이면 다 밝다.
public static class WarpSlotMath
{
    /// <summary>지금 시각, 쓸 수 있게 되는 시각, 쿨타임 길이로 남은 비율(0~1). 길이가 0 이하면 0.</summary>
    public static float Shade(double _now, double _readyAt, double _duration)
    {
        if (_duration <= 0d)
        {
            return 0f;
        }

        return (float)Math.Clamp((_readyAt - _now) / _duration, 0d, 1d);
    }
}
