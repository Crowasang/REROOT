// 쿨타임(목재 순간이동). 시작한 시각과 길이로 남은 초를 계산한다. 순수 계산.
public class Cooldown
{
    private double _readyAt;

    /// <summary>지금(now)부터 seconds초 동안 쓸 수 없다. 0 이하면 바로 쓸 수 있다.</summary>
    public void Start(double _now, float _seconds)
    {
        _readyAt = _seconds > 0f ? _now + _seconds : _now;
    }

    public bool IsReady(double _now) => _now >= _readyAt;

    /// <summary>남은 초(0 이상).</summary>
    public double Remaining(double _now) => _now >= _readyAt ? 0d : _readyAt - _now;
}
