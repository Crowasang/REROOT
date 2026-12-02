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

    [Test]
    public void DamageMultiplier_GrowsPerPrestige()
    {
        Assert.AreEqual(1f, PrestigeRule.DamageMultiplier(0, 1f));
        Assert.AreEqual(2f, PrestigeRule.DamageMultiplier(1, 1f));
        Assert.AreEqual(4f, PrestigeRule.DamageMultiplier(3, 1f));
        Assert.AreEqual(1.5f, PrestigeRule.DamageMultiplier(1, 0.5f));
    }

    [Test]
    public void Seeds_GrowPerPrestige()
    {
        // 기본 1개 + 지금까지 한 환생 횟수 × 1개
        Assert.AreEqual(1, PrestigeRule.SeedsForPrestige(1, 1, 0));
        Assert.AreEqual(2, PrestigeRule.SeedsForPrestige(1, 1, 1));
        Assert.AreEqual(4, PrestigeRule.SeedsForPrestige(1, 1, 3));
        Assert.AreEqual(1, PrestigeRule.SeedsForPrestige(1, 0, 3));
    }

    [Test]
    public void RequiredUnlockIndex_FollowsCountThenStaysAtLast()
    {
        Assert.AreEqual(0, PrestigeRule.RequiredUnlockIndex(0, 3));
        Assert.AreEqual(1, PrestigeRule.RequiredUnlockIndex(1, 3));
        Assert.AreEqual(2, PrestigeRule.RequiredUnlockIndex(5, 3));
        Assert.AreEqual(-1, PrestigeRule.RequiredUnlockIndex(0, 0));
    }
}
