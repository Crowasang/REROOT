using NUnit.Framework;

// 숲 가운데서 멀수록 나무가 단단하고(체력) 보상도 많다. 배율 = 1 + 거리 / 기준 거리 × 기준 거리마다 늘어나는 양.
public class TreeHardnessTests
{
    [Test]
    public void Multiplier_AtCenter_One()
    {
        Assert.AreEqual(1f, TreeHardness.Multiplier(0f, 100f, 0.5f), 1e-5f);
    }

    [Test]
    public void Multiplier_GrowsWithDistance()
    {
        Assert.AreEqual(1.5f, TreeHardness.Multiplier(100f, 100f, 0.5f), 1e-5f);
        Assert.AreEqual(6f, TreeHardness.Multiplier(1000f, 100f, 0.5f), 1e-5f);
    }

    [Test]
    public void Multiplier_ZeroGrowth_AlwaysOne()
    {
        Assert.AreEqual(1f, TreeHardness.Multiplier(800f, 100f, 0f), 1e-5f);
    }

    [Test]
    public void Scale_RoundsAndAtLeastOne()
    {
        Assert.AreEqual(18, TreeHardness.Scale(12, 1.5f));
        Assert.AreEqual(6, TreeHardness.Scale(5, 1.25f));
        Assert.AreEqual(1, TreeHardness.Scale(0, 3f));
    }
}
