using NUnit.Framework;

// 프레임 제한: 창이 앞에 있으면 모니터 주사율에 맞추고(수직 동기화), 뒤로 가면 낮춰 CPU를 아낀다.
public class FrameRatePolicyTests
{
    [Test]
    public void Focused_UsesVSync()
    {
        Assert.AreEqual(1, FrameRatePolicy.VSyncCount(true));
    }

    [Test]
    public void Focused_TargetIsRoundedRefreshRate()
    {
        Assert.AreEqual(144, FrameRatePolicy.TargetFrameRate(true, 143.9));
    }

    [Test]
    public void Focused_UnknownRefreshRate_FallsBackTo60()
    {
        Assert.AreEqual(60, FrameRatePolicy.TargetFrameRate(true, 0));
    }

    [Test]
    public void Background_NoVSyncAndLowCap()
    {
        Assert.AreEqual(0, FrameRatePolicy.VSyncCount(false));
        Assert.AreEqual(FrameRatePolicy.BACKGROUND_FPS, FrameRatePolicy.TargetFrameRate(false, 144));
    }
}
