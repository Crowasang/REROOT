using System;

// 플레이 시간(순수). 세이브에 쌓인 시간에 이번에 방을 연 뒤 흐른 시간을 더한다. 시각은 쓰는 쪽이 넣는다(초).
public sealed class PlayClock
{
    private readonly double _savedSeconds;
    private readonly double _startTime;

    public PlayClock(double _savedSeconds, double _startTime)
    {
        this._savedSeconds = Math.Max(0d, _savedSeconds);
        this._startTime = _startTime;
    }

    /// <summary>지금까지 플레이 시간(초) = 저장된 시간 + (지금 − 시작 시각, 음수면 0).</summary>
    public double Total(double _now)
    {
        return _savedSeconds + Math.Max(0d, _now - _startTime);
    }
}
