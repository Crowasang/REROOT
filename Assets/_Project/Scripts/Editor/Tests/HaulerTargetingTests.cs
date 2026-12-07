using NUnit.Framework;

// 운반 드론: 다른 드론이 맡지 않은 사람 중 가방이 가장 많은 사람에게 가고, 가방의 비율만큼(올림) 가져간다.
public class HaulerTargetingTests
{
    [Test]
    public void Pick_MostFull()
    {
        Assert.AreEqual(1, HaulerTargeting.Pick(new[] { 3, 9, 5 }, new[] { false, false, false }));
    }

    [Test]
    public void Pick_SkipsClaimed()
    {
        Assert.AreEqual(2, HaulerTargeting.Pick(new[] { 3, 9, 5 }, new[] { false, true, false }));
    }

    [Test]
    public void Pick_AllEmpty_ReturnsMinusOne()
    {
        Assert.AreEqual(-1, HaulerTargeting.Pick(new[] { 0, 0 }, new[] { false, false }));
        Assert.AreEqual(-1, HaulerTargeting.Pick(new int[0], new bool[0]));
    }

    [Test]
    public void Pick_Tie_First()
    {
        Assert.AreEqual(0, HaulerTargeting.Pick(new[] { 4, 4 }, new[] { false, false }));
    }

    [Test]
    public void Pick_ClaimedListShorter_TreatsMissingAsFree()
    {
        Assert.AreEqual(1, HaulerTargeting.Pick(new[] { 3, 9 }, new bool[0]));
    }

    [Test]
    public void TakeAmount_Ratio()
    {
        Assert.AreEqual(3, HaulerTargeting.TakeAmount(10, 0.3f));
        Assert.AreEqual(3, HaulerTargeting.TakeAmount(7, 0.3f));
        Assert.AreEqual(10, HaulerTargeting.TakeAmount(10, 1f));
        Assert.AreEqual(10, HaulerTargeting.TakeAmount(10, 1.5f));
        Assert.AreEqual(0, HaulerTargeting.TakeAmount(0, 0.5f));
        Assert.AreEqual(0, HaulerTargeting.TakeAmount(10, 0f));
        Assert.AreEqual(1, HaulerTargeting.TakeAmount(1, 0.3f));
    }
}
