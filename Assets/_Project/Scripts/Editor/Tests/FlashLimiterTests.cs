using NUnit.Framework;

// 섬광 횟수 제한: 마지막 섬광에서 최소 간격이 지나야 다시 켠다(광과민성 기준 1초 3번 넘지 않게).
public class FlashLimiterTests
{
    [Test]
    public void First_Flashes()
    {
        FlashLimiter _limiter = new(0.5f);

        Assert.IsTrue(_limiter.TryFlash(10f));
    }

    [Test]
    public void WithinInterval_DoesNotFlash()
    {
        FlashLimiter _limiter = new(0.5f);
        _limiter.TryFlash(10f);

        Assert.IsFalse(_limiter.TryFlash(10.3f));
    }

    [Test]
    public void AfterInterval_Flashes()
    {
        FlashLimiter _limiter = new(0.5f);
        _limiter.TryFlash(10f);

        Assert.IsTrue(_limiter.TryFlash(10.5f));
    }

    [Test]
    public void SkippedFlash_DoesNotDelayNext()
    {
        FlashLimiter _limiter = new(0.5f);
        _limiter.TryFlash(10f);
        _limiter.TryFlash(10.4f);

        Assert.IsTrue(_limiter.TryFlash(10.5f));
    }

    [Test]
    public void ZeroInterval_AlwaysFlashes()
    {
        FlashLimiter _limiter = new(0f);
        _limiter.TryFlash(10f);

        Assert.IsTrue(_limiter.TryFlash(10f));
    }
}
