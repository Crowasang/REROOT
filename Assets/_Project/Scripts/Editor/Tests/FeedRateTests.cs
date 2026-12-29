using NUnit.Framework;

// 넣기 속도: 가방 크기와 상관없이 가득 찬 가방을 정해진 초 안에 비운다. 넣기 강화는 배율로 더 빠르게 한다.
public class FeedRateTests
{
    [Test]
    public void PerSecond_FullBackpack_EmptiesInEmptySeconds()
    {
        Assert.AreEqual(50f, FeedRate.PerSecond(100, 100, 2f, 1f, 0f), 0.001f);
        Assert.AreEqual(2500f, FeedRate.PerSecond(5000, 5000, 2f, 1f, 0f), 0.001f);
    }

    [Test]
    public void PerSecond_PartlyFilled_KeepsCapacitySpeed()
    {
        Assert.AreEqual(50f, FeedRate.PerSecond(100, 10, 2f, 1f, 0f), 0.001f);
    }

    [Test]
    public void PerSecond_OverCapacity_UsesCount()
    {
        Assert.AreEqual(150f, FeedRate.PerSecond(100, 300, 2f, 1f, 0f), 0.001f);
    }

    [Test]
    public void PerSecond_SpeedMultiplier_Scales()
    {
        Assert.AreEqual(100f, FeedRate.PerSecond(100, 100, 2f, 2f, 0f), 0.001f);
    }

    [Test]
    public void PerSecond_BelowMinimum_UsesMinimum()
    {
        Assert.AreEqual(10f, FeedRate.PerSecond(4, 4, 2f, 1f, 10f), 0.001f);
    }

    [Test]
    public void PerSecond_MinimumAlsoScalesWithMultiplier()
    {
        Assert.AreEqual(20f, FeedRate.PerSecond(4, 4, 2f, 2f, 10f), 0.001f);
    }

    [Test]
    public void PerSecond_ZeroOrNegativeSeconds_DoesNotDivideByZero()
    {
        float _rate = FeedRate.PerSecond(100, 100, 0f, 1f, 10f);

        Assert.IsFalse(float.IsInfinity(_rate));
        Assert.IsFalse(float.IsNaN(_rate));
        Assert.Greater(_rate, 0f);
    }
}
