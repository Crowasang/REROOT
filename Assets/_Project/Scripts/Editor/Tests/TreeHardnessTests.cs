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

    // 체력은 거리 제곱 몫이 더해져 멀수록 급하게 단단해진다(가운데는 그대로 1배).
    [TestCase(0f, 1f)]
    [TestCase(100f, 3.5f)]
    [TestCase(500f, 53.5f)]
    public void HealthMultiplier_AddsSquaredGrowth(float _distance, float _expected)
    {
        Assert.AreEqual(_expected, TreeHardness.HealthMultiplier(_distance, 100f, 0.5f, 2f), 1e-4f);
    }

    [Test]
    public void HealthMultiplier_NoSquaredGrowth_SameAsMultiplier()
    {
        Assert.AreEqual(3.5f, TreeHardness.HealthMultiplier(500f, 100f, 0.5f, 0f), 1e-5f);
    }

    // 보상은 단계로: 50m까지 딱 1배, 50~150m 1.5배, 150~250m 2배.
    [TestCase(0f, 1f)]
    [TestCase(22f, 1f)]
    [TestCase(49f, 1f)]
    [TestCase(51f, 1.5f)]
    [TestCase(149f, 1.5f)]
    [TestCase(200f, 2f)]
    public void SteppedMultiplier_RisesInSteps(float _distance, float _expected)
    {
        Assert.AreEqual(_expected, TreeHardness.SteppedMultiplier(_distance, 100f, 0.5f), 1e-5f);
    }

    [Test]
    public void Scale_RoundsAndAtLeastOne()
    {
        Assert.AreEqual(18, TreeHardness.Scale(12, 1.5f));
        Assert.AreEqual(6, TreeHardness.Scale(5, 1.25f));
        Assert.AreEqual(1, TreeHardness.Scale(0, 3f));
    }
}
