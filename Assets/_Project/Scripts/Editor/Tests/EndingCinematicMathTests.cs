using NUnit.Framework;
using UnityEngine;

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
    public void Fade_WhileTreeFalls_StaysClear()
    {
        Assert.AreEqual(0f, EndingCinematicMath.FadeAlpha(EndingPhase.Glow, 0.5f), 1e-4f);
        Assert.AreEqual(0f, EndingCinematicMath.FadeAlpha(EndingPhase.Topple, 0.5f), 1e-4f);
        Assert.AreEqual(0f, EndingCinematicMath.FadeAlpha(EndingPhase.Impact, 1f), 1e-4f);
    }

    // 땅에 부딪히면 살짝 튀었다가 다시 눕는다(더 깊이 파고들지는 않는다).
    [Test]
    public void WorldTreeFall_BouncesALittleOnImpact()
    {
        float _middle = EndingCinematicMath.WorldTreeFall(EndingPhase.Impact, 0.3f);

        Assert.AreEqual(1f, EndingCinematicMath.WorldTreeFall(EndingPhase.Impact, 0f), 1e-4f);
        Assert.That(_middle, Is.InRange(0.93f, 0.999f));
        Assert.AreEqual(1f, EndingCinematicMath.WorldTreeFall(EndingPhase.Impact, 1f), 1e-4f);
    }

    // 번쩍이지 않고 서서히 밝아진다(번쩍임에 민감한 사람).
    [Test]
    public void CrackGlow_RisesSmoothlyDuringGlow()
    {
        float _previous = 0f;
        for (int i = 0; i <= 20; i++)
        {
            float _glow = EndingCinematicMath.CrackGlow(EndingPhase.Glow, i / 20f);
            Assert.That(_glow - _previous, Is.InRange(0f, 0.1f));
            _previous = _glow;
        }

        Assert.AreEqual(1f, _previous, 1e-4f);
        Assert.AreEqual(1f, EndingCinematicMath.CrackGlow(EndingPhase.Topple, 0.5f), 1e-4f);
    }

    [Test]
    public void ImpactShake_StrongestAtHit_GoneAtEnd()
    {
        Assert.AreEqual(0f, EndingCinematicMath.ImpactShake(EndingPhase.Topple, 1f), 1e-4f);
        Assert.AreEqual(1f, EndingCinematicMath.ImpactShake(EndingPhase.Impact, 0f), 1e-4f);
        Assert.Less(EndingCinematicMath.ImpactShake(EndingPhase.Impact, 0.5f), 0.5f);
        Assert.AreEqual(0f, EndingCinematicMath.ImpactShake(EndingPhase.Impact, 1f), 1e-4f);
    }

    [TestCase(EndingPhase.Glow, false)]
    [TestCase(EndingPhase.Topple, true)]
    [TestCase(EndingPhase.Impact, true)]
    [TestCase(EndingPhase.FadeOut, true)]
    [TestCase(EndingPhase.Black, false)]
    public void IsFallShot_FromToppleUntilBlack(EndingPhase _phase, bool _isFallShot)
    {
        Assert.AreEqual(_isFallShot, EndingCinematicMath.IsFallShot(_phase));
    }

    [Test]
    public void WorldTreeFall_SpeedsUpDuringTopple()
    {
        Assert.AreEqual(0f, EndingCinematicMath.WorldTreeFall(EndingPhase.Glow, 1f), 1e-4f);
        Assert.AreEqual(0f, EndingCinematicMath.WorldTreeFall(EndingPhase.Topple, 0f), 1e-4f);
        float _firstHalf = EndingCinematicMath.WorldTreeFall(EndingPhase.Topple, 0.5f);
        Assert.That(_firstHalf, Is.InRange(0.05f, 0.25f), "앞 절반은 천천히 기운다");
        Assert.AreEqual(1f, EndingCinematicMath.WorldTreeFall(EndingPhase.Topple, 1f), 1e-4f);
        Assert.AreEqual(1f, EndingCinematicMath.WorldTreeFall(EndingPhase.FadeOut, 0.5f), 1e-4f);
        Assert.AreEqual(1f, EndingCinematicMath.WorldTreeFall(EndingPhase.Walk, 0f), 1e-4f);
    }

    [TestCase(EndingPhase.Topple, false)]
    [TestCase(EndingPhase.Impact, false)]
    [TestCase(EndingPhase.FadeOut, false)]
    [TestCase(EndingPhase.Black, true)]
    [TestCase(EndingPhase.FadeIn, true)]
    [TestCase(EndingPhase.Ring, true)]
    [TestCase(EndingPhase.Done, true)]
    public void WorldTreeGone_OnceScreenIsBlack(EndingPhase _phase, bool _isGone)
    {
        Assert.AreEqual(_isGone, EndingCinematicMath.IsWorldTreeGone(_phase));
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
    public void HasReached_BeforePhase_False()
    {
        Assert.IsFalse(EndingCinematicMath.HasReached(EndingPhase.Walk, 0.99f, EndingPhase.Plant, 0.3f));
    }

    [Test]
    public void HasReached_InPhase_FromMoment()
    {
        Assert.IsFalse(EndingCinematicMath.HasReached(EndingPhase.Plant, 0.29f, EndingPhase.Plant, 0.3f));
        Assert.IsTrue(EndingCinematicMath.HasReached(EndingPhase.Plant, 0.3f, EndingPhase.Plant, 0.3f));
    }

    [Test]
    public void HasReached_AfterPhase_True()
    {
        Assert.IsTrue(EndingCinematicMath.HasReached(EndingPhase.Sprout, 0f, EndingPhase.Plant, 0.3f));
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
    public void ScreenAlpha_ArrivedBeforeBlack_FollowsFade()
    {
        Assert.AreEqual(0.5f, EndingCinematicMath.ScreenAlpha(EndingPhase.FadeOut, EndingPhase.FadeOut, 0.5f), 1e-4f);
        // 까만 동안 첫 프레임도 까맣다(자리 잡기 전에 밝게 번쩍이지 않게)
        Assert.AreEqual(1f, EndingCinematicMath.ScreenAlpha(EndingPhase.FadeOut, EndingPhase.Black, 0f), 1e-4f);
        Assert.AreEqual(0.75f, EndingCinematicMath.ScreenAlpha(EndingPhase.FadeOut, EndingPhase.FadeIn, 0.25f), 1e-4f);
    }

    [Test]
    public void ScreenAlpha_ArrivedInBlack_FadesIn()
    {
        Assert.AreEqual(1f, EndingCinematicMath.ScreenAlpha(EndingPhase.Black, EndingPhase.Black, 0.5f), 1e-4f);
        Assert.AreEqual(0.5f, EndingCinematicMath.ScreenAlpha(EndingPhase.Black, EndingPhase.FadeIn, 0.5f), 1e-4f);
    }

    [Test]
    public void ScreenAlpha_ArrivedAfterBlack_NeverDark()
    {
        Assert.AreEqual(0f, EndingCinematicMath.ScreenAlpha(EndingPhase.FadeIn, EndingPhase.FadeIn, 0.2f), 1e-4f);
        Assert.AreEqual(0f, EndingCinematicMath.ScreenAlpha(EndingPhase.Plant, EndingPhase.Plant, 0.2f), 1e-4f);
    }

    [Test]
    public void SeedPoint_NoHand_AtPlantSpot()
    {
        Vector3 _spot = new(1f, 0.05f, 2f);

        Assert.AreEqual(_spot, EndingCinematicMath.SeedPoint(false, null, _spot));
    }

    [Test]
    public void SeedPoint_InHandUntilPlanted()
    {
        var _hand = new GameObject("Hand");
        try
        {
            _hand.transform.position = new Vector3(3f, 0.4f, 1f);
            Vector3 _spot = new(1f, 0.05f, 2f);

            Assert.AreEqual(_hand.transform.position, EndingCinematicMath.SeedPoint(false, _hand.transform, _spot));
            Assert.AreEqual(_spot, EndingCinematicMath.SeedPoint(true, _hand.transform, _spot));
        }
        finally
        {
            Object.DestroyImmediate(_hand);
        }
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
