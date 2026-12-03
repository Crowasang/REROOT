// 서버가 플레이어 한 명의 타격 간격을 검사한다(순수 계산).
// 공격 속도에서 나온 간격에 허용 비율을 곱한 것보다 빨리 온 타격은 버린다(네트워크 지터 여유).
public sealed class HitRateLimiter
{
    private double _lastAcceptedTime = double.NegativeInfinity;

    /// <summary>타격을 받아도 되면 true. 받은 타격만 마지막 시각으로 기억한다.</summary>
    public bool TryAccept(double _now, float _attacksPerSecond, float _tolerance)
    {
        double _interval = 1.0 / System.Math.Max(0.1f, _attacksPerSecond) * _tolerance;
        if (_now - _lastAcceptedTime < _interval)
        {
            return false;
        }

        _lastAcceptedTime = _now;
        return true;
    }

    /// <summary>마지막 타격 기록을 지운다(풀에서 다시 스폰할 때).</summary>
    public void Reset()
    {
        _lastAcceptedTime = double.NegativeInfinity;
    }
}
