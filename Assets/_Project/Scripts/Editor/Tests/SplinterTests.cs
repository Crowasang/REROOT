using NUnit.Framework;

// Splinter: 쓰러뜨린 피해의 비율만큼 주변 나무에도 준다(반올림, 최소 1, 비율 0 이하면 0).
public class SplinterTests
{
    [Test]
    public void Damage_RoundsRatio()
    {
        Assert.AreEqual(3, Splinter.Damage(10, 0.25f));
    }

    [Test]
    public void Damage_SmallRatio_AtLeastOne()
    {
        Assert.AreEqual(1, Splinter.Damage(1, 0.1f));
    }

    [Test]
    public void Damage_ZeroOrNegativeRatio_Zero()
    {
        Assert.AreEqual(0, Splinter.Damage(10, 0f));
        Assert.AreEqual(0, Splinter.Damage(10, -1f));
    }
}
