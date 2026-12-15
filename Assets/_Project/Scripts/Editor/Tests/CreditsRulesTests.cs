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
}
