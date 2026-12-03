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
