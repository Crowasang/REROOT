// 서버가 플레이어 한 명의 타격 간격을 검사한다(순수 계산).
// 다음 타격이 올 때를 정해 두고, 그보다 여유(허용 비율이 남긴 만큼, 적어도 MIN_SLACK)보다 더 일찍 온 타격은 버린다.
// 앞 타격이 도착한 때부터 재면, 공격이 빠를 때 하나만 늦어도 제때 온 다음 타격이 버려진다.
public sealed class HitRateLimiter
{
    // 네트워크·프레임 흔들림으로 봐주는 가장 작은 시간(초)
    private const double MIN_SLACK = 0.15;

    private double _nextTime = double.NegativeInfinity;

    /// <summary>타격을 받아도 되면 true. 받은 타격만 다음 때를 미룬다(오래 이어지는 연타는 공격 속도를 넘지 못한다).</summary>
    public bool TryAccept(double _now, float _attacksPerSecond, float _tolerance)
    {
        double _interval = 1.0 / System.Math.Max(0.1f, _attacksPerSecond);
        double _slack = System.Math.Max(MIN_SLACK, _interval * (1.0 - _tolerance));
        if (_now < _nextTime - _slack)
        {
            return false;
        }

        _nextTime = System.Math.Max(_now, _nextTime) + _interval;
        return true;
    }

    /// <summary>마지막 타격 기록을 지운다(풀에서 다시 스폰할 때).</summary>
    public void Reset()
    {
        _nextTime = double.NegativeInfinity;
    }
}
