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

    // 플레이어가 움직여도 드론이 내려오다 다시 올라가며 놓치지 않게, 높이는 보지 않고 가로 거리만 본다.
    [Test]
    public void IsInPickupRange_HighAboveButHorizontallyClose_True()
    {
        Assert.IsTrue(HaulerTargeting.IsInPickupRange(new UnityEngine.Vector3(1f, 12f, 1f), new UnityEngine.Vector3(3f, 0f, 3f), 4f));
    }

    [Test]
    public void IsInPickupRange_HorizontallyFar_False()
    {
        Assert.IsFalse(HaulerTargeting.IsInPickupRange(new UnityEngine.Vector3(0f, 2f, 0f), new UnityEngine.Vector3(5f, 0f, 0f), 4f));
    }
}
