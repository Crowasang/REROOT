using NUnit.Framework;

// 환생 조건: 정해진 스테이지를 열었고, 이번 회차에 번 목재가 기준 × 배율^환생횟수 이상이고, 최대 횟수를 넘지 않았을 때
public class PrestigeRuleTests
{
    [Test]
    public void Requirement_GrowsByMultiplier()
    {
        Assert.AreEqual(5000, PrestigeRule.RequiredWood(5000, 1.5f, 0));
        Assert.AreEqual(7500, PrestigeRule.RequiredWood(5000, 1.5f, 1));
        Assert.AreEqual(11250, PrestigeRule.RequiredWood(5000, 1.5f, 2));
    }

    [Test]
    public void CanPrestige_NeedsEnoughWood()
    {
        Assert.IsFalse(PrestigeRule.CanPrestige(true, 4999, 5000, 0, 4));
        Assert.IsTrue(PrestigeRule.CanPrestige(true, 5000, 5000, 0, 4));
    }

    [Test]
    public void CanPrestige_NeedsStageReached()
    {
        Assert.IsFalse(PrestigeRule.CanPrestige(false, 999999, 0, 0, 4));
    }

    [Test]
    public void CanPrestige_StopsAtMax()
    {
        Assert.IsFalse(PrestigeRule.CanPrestige(true, 999999, 5000, 4, 4));
    }
}
