using NUnit.Framework;

// Splinter: 주변 나무는 비율만큼의 확률로 휘두르기와 같은 피해를 통째로 받는다. 안 걸리면 0(흔들리기만 하는 나무가 없게).
public class SplinterTests
{
    [Test]
    public void Damage_RollBelowRatio_FullHit()
    {
        Assert.AreEqual(5, Splinter.Damage(5, 0.2f, 0.19f));
    }

    [Test]
    public void Damage_RollAtOrAboveRatio_Zero()
    {
        Assert.AreEqual(0, Splinter.Damage(5, 0.2f, 0.2f));
        Assert.AreEqual(0, Splinter.Damage(5, 0.2f, 0.9f));
    }

    // Random.value는 1도 나온다. 100% 이상이면 늘 맞는다.
    [Test]
    public void Damage_RatioOne_AlwaysHits()
    {
        Assert.AreEqual(5, Splinter.Damage(5, 1f, 1f));
    }

    // 100%를 넘는 몫은 피해로 더한다(유물처럼 단단한 나무용).
    [Test]
    public void Damage_RatioAboveOne_ScalesDamage()
    {
        Assert.AreEqual(10, Splinter.Damage(5, 2f, 0.5f));
    }

    [Test]
    public void Damage_ZeroOrNegativeRatio_Zero()
    {
        Assert.AreEqual(0, Splinter.Damage(10, 0f, 0f));
        Assert.AreEqual(0, Splinter.Damage(10, -1f, 0f));
    }
}
