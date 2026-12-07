using NUnit.Framework;

// 확률 판정(두 번 치기·행운 수확·스킬): roll(0~1)이 확률보다 작으면 맞음.
public class ChanceRollTests
{
    [Test]
    public void Hit_ZeroChance_NeverHits()
    {
        Assert.IsFalse(ChanceRoll.Hit(0f, 0f));
    }

    [Test]
    public void Hit_FullChance_AlwaysHits()
    {
        Assert.IsTrue(ChanceRoll.Hit(1f, 0.999f));
    }

    [Test]
    public void Hit_RollBelowChance_Hits()
    {
        Assert.IsTrue(ChanceRoll.Hit(0.3f, 0.29f));
        Assert.IsFalse(ChanceRoll.Hit(0.3f, 0.3f));
    }

    [Test]
    public void Hit_NegativeChance_NeverHits()
    {
        Assert.IsFalse(ChanceRoll.Hit(-1f, 0f));
    }

    [Test]
    public void DoubleIf_Hit_Doubles()
    {
        Assert.AreEqual(10, ChanceRoll.DoubleIf(5, 1f, 0.5f));
        Assert.AreEqual(5, ChanceRoll.DoubleIf(5, 0f, 0f));
    }
}
