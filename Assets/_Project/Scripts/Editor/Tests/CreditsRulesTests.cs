using NUnit.Framework;

// 크레딧 진행 규칙: Credits 단계에서만 올라가고, 그 단계에서 모두 표를 내면 일찍 끝난다.
public class CreditsRulesTests
{
    [Test]
    public void IsRolling_OnlyInCredits()
    {
        Assert.IsTrue(CreditsRules.IsRolling(EndingPhase.Credits));
        Assert.IsFalse(CreditsRules.IsRolling(EndingPhase.Hold));
        Assert.IsFalse(CreditsRules.IsRolling(EndingPhase.Done));
    }

    [Test]
    public void ShouldEndEarly_OnlyWhenAllVotedInCredits()
    {
        Assert.IsTrue(CreditsRules.ShouldEndEarly(EndingPhase.Credits, true));
        Assert.IsFalse(CreditsRules.ShouldEndEarly(EndingPhase.Credits, false));
        Assert.IsFalse(CreditsRules.ShouldEndEarly(EndingPhase.Hold, true));
    }

    [Test]
    public void ScrollProgress_ReachesEndBeforeHold()
    {
        // 40초 중 마지막 5초는 "Thanks for playing"이 가운데 머문다.
        Assert.AreEqual(0f, CreditsRules.ScrollProgress(0f, 40f, 5f), 1e-4f);
        Assert.AreEqual(0.5f, CreditsRules.ScrollProgress(17.5f / 40f, 40f, 5f), 1e-4f);
        Assert.AreEqual(1f, CreditsRules.ScrollProgress(35f / 40f, 40f, 5f), 1e-4f);
        Assert.AreEqual(1f, CreditsRules.ScrollProgress(1f, 40f, 5f), 1e-4f);
    }

    [Test]
    public void ScrollProgress_HoldLongerThanCredits_StillScrolls()
    {
        Assert.AreEqual(0.5f, CreditsRules.ScrollProgress(0.5f, 4f, 10f), 1e-4f);
    }
}
