// 섬광 횟수 제한: 마지막으로 켠 섬광에서 최소 간격이 지나야 다시 켠다.
// 광과민성 기준(넓은 번쩍임 1초 3번 넘게)을 넘지 않게 번개 섬광에 쓴다. 건너뛴 섬광은 간격을 늘리지 않는다.
public sealed class FlashLimiter
{
    private readonly float _minInterval;
    private float _lastFlash = float.NegativeInfinity;

    public FlashLimiter(float _minInterval)
    {
        this._minInterval = _minInterval;
    }

    public bool TryFlash(float _now)
    {
        if (_now - _lastFlash < _minInterval)
        {
            return false;
        }

        _lastFlash = _now;
        return true;
    }
}
