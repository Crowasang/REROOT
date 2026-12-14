using NUnit.Framework;

public class EndingCinematicMathTests
{
    [Test]
    public void Fade_FadeOut_GoesToBlack()
    {
        Assert.AreEqual(0f, EndingCinematicMath.FadeAlpha(EndingPhase.FadeOut, 0f), 1e-4f);
        Assert.AreEqual(0.5f, EndingCinematicMath.FadeAlpha(EndingPhase.FadeOut, 0.5f), 1e-4f);
        Assert.AreEqual(1f, EndingCinematicMath.FadeAlpha(EndingPhase.FadeOut, 1f), 1e-4f);
    }

    [Test]
    public void Fade_Black_Full()
    {
        Assert.AreEqual(1f, EndingCinematicMath.FadeAlpha(EndingPhase.Black, 0.3f), 1e-4f);
    }

    [Test]
    public void Fade_FadeIn_BackToClear()
    {
        Assert.AreEqual(1f, EndingCinematicMath.FadeAlpha(EndingPhase.FadeIn, 0f), 1e-4f);
        Assert.AreEqual(0f, EndingCinematicMath.FadeAlpha(EndingPhase.FadeIn, 1f), 1e-4f);
    }

    [TestCase(EndingPhase.Walk)]
    [TestCase(EndingPhase.Plant)]
    [TestCase(EndingPhase.Ring)]
    [TestCase(EndingPhase.Done)]
    public void Fade_AfterFadeIn_Clear(EndingPhase _phase)
    {
        Assert.AreEqual(0f, EndingCinematicMath.FadeAlpha(_phase, 0.5f), 1e-4f);
    }

    [Test]
    public void Sprout_StartsZeroEndsOne()
    {
        Assert.AreEqual(0f, EndingCinematicMath.SproutScale(0f), 1e-4f);
        Assert.AreEqual(1f, EndingCinematicMath.SproutScale(1f), 1e-4f);
    }

    [Test]
    public void Sprout_OvershootsInMiddle()
    {
        float _max = 0f;
        for (int i = 0; i <= 100; i++)
        {
            _max = System.Math.Max(_max, EndingCinematicMath.SproutScale(i / 100f));
        }

        Assert.Greater(_max, 1.02f);
        Assert.Less(_max, 1.3f);
    }

    [Test]
    public void Sprout_ClampsOutside()
    {
        Assert.AreEqual(0f, EndingCinematicMath.SproutScale(-1f), 1e-4f);
        Assert.AreEqual(1f, EndingCinematicMath.SproutScale(2f), 1e-4f);
    }

    [Test]
    public void RingRadius_StartsSlowReachesEnd()
    {
        Assert.AreEqual(0f, EndingCinematicMath.RingRadius(0f, 1000f), 1e-3f);
        Assert.AreEqual(1000f, EndingCinematicMath.RingRadius(1f, 1000f), 1e-3f);
        // 처음엔 천천히(가까운 숲을 지나는 모습이 보이게)
        Assert.Less(EndingCinematicMath.RingRadius(0.3f, 1000f), 150f);
    }

    [Test]
    public void WatcherIndex_RankAmongOthersSkippingPlanter()
    {
        ulong[] _players = { 5, 0, 3, 1 };

        Assert.AreEqual(0, EndingCinematicMath.WatcherIndex(0, 3, _players));
        Assert.AreEqual(1, EndingCinematicMath.WatcherIndex(1, 3, _players));
        Assert.AreEqual(2, EndingCinematicMath.WatcherIndex(5, 3, _players));
    }

    [Test]
    public void WatcherIndex_PlanterGone_AllWatch()
    {
        ulong[] _players = { 2, 4 };

        Assert.AreEqual(0, EndingCinematicMath.WatcherIndex(2, 9, _players));
        Assert.AreEqual(1, EndingCinematicMath.WatcherIndex(4, 9, _players));
    }

    [Test]
    public void WatcherIndex_NotListed_Zero()
    {
        Assert.AreEqual(0, EndingCinematicMath.WatcherIndex(7, 1, new ulong[] { 1 }));
    }
}
