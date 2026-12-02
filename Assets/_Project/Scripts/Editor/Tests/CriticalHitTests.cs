using NUnit.Framework;

// 치명타: 확률(0~1)보다 작은 주사위가 나오면 피해에 배율을 곱한다.
public class CriticalHitTests
{
    [Test]
    public void ZeroChance_NeverCritical()
    {
        Assert.IsFalse(CriticalHit.IsCritical(0f, 0f));
        Assert.AreEqual(3, CriticalHit.Apply(3, 0f, 2f, 0f));
    }

    [Test]
    public void FullChance_AlwaysCritical()
    {
        Assert.IsTrue(CriticalHit.IsCritical(1f, 0.999f));
        Assert.AreEqual(6, CriticalHit.Apply(3, 1f, 2f, 0.999f));
    }

    [Test]
    public void RollBelowChance_Critical()
    {
        Assert.IsTrue(CriticalHit.IsCritical(0.3f, 0.29f));
        Assert.IsFalse(CriticalHit.IsCritical(0.3f, 0.3f));
        Assert.IsFalse(CriticalHit.IsCritical(0.3f, 0.8f));
    }

    [Test]
    public void Multiplier_RoundsAndKeepsAtLeastOne()
    {
        Assert.AreEqual(8, CriticalHit.Apply(5, 1f, 1.5f, 0f)); // 7.5 → 8
        Assert.AreEqual(1, CriticalHit.Apply(1, 1f, 0.2f, 0f)); // 0.2 → 최소 1
    }
}
