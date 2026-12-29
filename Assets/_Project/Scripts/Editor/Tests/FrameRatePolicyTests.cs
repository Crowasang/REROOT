using NUnit.Framework;

// 프레임 제한: 창이 앞에 있으면 고른 제한(없으면 모니터 주사율)에 맞추고, 뒤로 가면 낮춰 CPU를 아낀다.
public class FrameRatePolicyTests
{
    [Test]
    public void Monitor_UsesVSyncAndRoundedRefreshRate()
    {
        Assert.AreEqual(1, FrameRatePolicy.VSyncCount(true, 143.9, FrameRatePolicy.MONITOR));
        Assert.AreEqual(144, FrameRatePolicy.TargetFrameRate(true, 143.9, FrameRatePolicy.MONITOR));
    }

    [Test]
    public void UnknownRefreshRate_FallsBackTo60()
    {
        Assert.AreEqual(60, FrameRatePolicy.TargetFrameRate(true, 0, FrameRatePolicy.MONITOR));
    }

    [TestCase(59.94, 60, 1, 60)]
    [TestCase(120, 60, 2, 60)]
    [TestCase(119.88, 60, 2, 60)]
    [TestCase(240, 60, 4, 60)]
    [TestCase(240, 120, 2, 120)]
    [TestCase(144, 60, 0, 60)]
    [TestCase(165, 60, 0, 60)]
    [TestCase(144, 120, 0, 120)]
    [TestCase(60, 120, 1, 60)]
    [TestCase(360, 60, 0, 60)]
    public void Limit_UsesVSyncOnlyWhenRefreshIsMultiple(double _refresh, int _limit, int _vsync, int _target)
    {
        Assert.AreEqual(_vsync, FrameRatePolicy.VSyncCount(true, _refresh, _limit));
        Assert.AreEqual(_target, FrameRatePolicy.TargetFrameRate(true, _refresh, _limit));
    }

    [Test]
    public void Background_NoVSyncAndLowCap()
    {
        Assert.AreEqual(0, FrameRatePolicy.VSyncCount(false, 144, 60));
        Assert.AreEqual(FrameRatePolicy.BACKGROUND_FPS, FrameRatePolicy.TargetFrameRate(false, 144, 60));
    }
}
