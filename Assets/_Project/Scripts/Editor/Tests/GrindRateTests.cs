using NUnit.Framework;

// 분쇄기 기본 속도: 1인당 속도 × (1 + 추가 인원 몫 × (인원 − 1)). 인원이 늘면 분쇄기도 빨라져 협동할수록 돈을 더 번다.
public class GrindRateTests
{
    [Test]
    public void BasePerSecond_OnePlayer_IsPerPlayerSpeed()
    {
        Assert.AreEqual(2f, GrindRate.BasePerSecond(2f, 1, 0.5f), 0.001f);
    }

    [Test]
    public void BasePerSecond_EachExtraPlayer_AddsShare()
    {
        Assert.AreEqual(3f, GrindRate.BasePerSecond(2f, 2, 0.5f), 0.001f);
        Assert.AreEqual(5f, GrindRate.BasePerSecond(2f, 4, 0.5f), 0.001f);
    }

    [Test]
    public void BasePerSecond_FullShare_ScalesLinearly()
    {
        Assert.AreEqual(8f, GrindRate.BasePerSecond(2f, 4, 1f), 0.001f);
    }

    [Test]
    public void BasePerSecond_NoPlayers_CountsAsOne()
    {
        Assert.AreEqual(2f, GrindRate.BasePerSecond(2f, 0, 0.5f), 0.001f);
    }

    [Test]
    public void BasePerSecond_NegativeValues_AreZero()
    {
        Assert.AreEqual(0f, GrindRate.BasePerSecond(-1f, 3, 0.5f), 0.001f);
        Assert.AreEqual(2f, GrindRate.BasePerSecond(2f, 3, -1f), 0.001f);
    }
}
