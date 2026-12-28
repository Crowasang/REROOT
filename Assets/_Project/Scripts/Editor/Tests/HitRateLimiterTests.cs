using NUnit.Framework;

// 서버 타격 간격 검사: 첫 타격은 받고, 공격 속도에 맞는 간격(× 허용 비율) 안의 타격은 버린다.
public class HitRateLimiterTests
{
    [Test]
    public void FirstHit_IsAccepted()
    {
        HitRateLimiter _limiter = new();
        Assert.IsTrue(_limiter.TryAccept(0.0, 2f, 0.8f));
    }

    [Test]
    public void HitInsideInterval_IsRejected()
    {
        HitRateLimiter _limiter = new();
        _limiter.TryAccept(0.0, 2f, 0.8f);
        // 간격 = 1/2 × 0.8 = 0.4초
        Assert.IsFalse(_limiter.TryAccept(0.3, 2f, 0.8f));
    }

    [Test]
    public void HitAfterInterval_IsAccepted()
    {
        HitRateLimiter _limiter = new();
        _limiter.TryAccept(0.0, 2f, 0.8f);
        Assert.IsTrue(_limiter.TryAccept(0.41, 2f, 0.8f));
    }

    [Test]
    public void RejectedHit_DoesNotMoveLastAcceptedTime()
    {
        HitRateLimiter _limiter = new();
        _limiter.TryAccept(0.0, 2f, 0.8f);
        _limiter.TryAccept(0.3, 2f, 0.8f);
        Assert.IsTrue(_limiter.TryAccept(0.45, 2f, 0.8f));
    }

    // 공격이 빠를 때 타격 하나가 네트워크에서 0.1초 늦어도, 제때 온 다음 타격을 버리지 않는다.
    [Test]
    public void LateHit_DoesNotDropNextOnTimeHit()
    {
        HitRateLimiter _limiter = new();
        const float _rate = 3.84f;
        double _interval = 1.0 / _rate;
        for (int i = 0; i < 20; i++)
        {
            double _delay = i % 4 == 1 ? 0.1 : 0.0;
            Assert.IsTrue(_limiter.TryAccept(i * _interval + _delay, _rate, 0.8f), $"{i}번째 타격");
        }
    }

    // 늦게 온 것을 봐주더라도 오래 이어지는 연타는 공격 속도를 넘지 못한다.
    [Test]
    public void Spam_StaysAtAttackRate()
    {
        HitRateLimiter _limiter = new();
        int _accepted = 0;
        for (int i = 0; i < 1000; i++)
        {
            _accepted += _limiter.TryAccept(i * 0.01, 3.84f, 0.8f) ? 1 : 0;
        }

        Assert.LessOrEqual(_accepted, 41, "10초 동안 38번 남짓이어야 한다");
    }

    [Test]
    public void Reset_AcceptsNextHitImmediately()
    {
        HitRateLimiter _limiter = new();
        _limiter.TryAccept(0.0, 2f, 0.8f);
        _limiter.Reset();
        Assert.IsTrue(_limiter.TryAccept(0.1, 2f, 0.8f));
    }

    [Test]
    public void ZeroAttackRate_DoesNotDivideByZero()
    {
        HitRateLimiter _limiter = new();
        Assert.IsTrue(_limiter.TryAccept(0.0, 0f, 0.8f));
        Assert.IsFalse(_limiter.TryAccept(1.0, 0f, 0.8f));
    }
}
