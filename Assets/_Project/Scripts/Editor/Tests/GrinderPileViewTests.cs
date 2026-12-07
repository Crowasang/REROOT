using NUnit.Framework;

// 분쇄기 통나무 더미: 안에 든 양에 맞춰 켜는 칸 수(올림, 칸 수를 넘지 않음).
public class GrinderPileViewTests
{
    [Test]
    public void CountActiveSlots_Empty_ReturnsZero()
    {
        Assert.AreEqual(0, GrinderPileView.CountActiveSlots(0, 100, 40));
    }

    [Test]
    public void CountActiveSlots_OneWood_ShowsOneSlot()
    {
        Assert.AreEqual(1, GrinderPileView.CountActiveSlots(1, 100, 40));
    }

    [Test]
    public void CountActiveSlots_Half_ShowsHalfSlots()
    {
        Assert.AreEqual(20, GrinderPileView.CountActiveSlots(50, 100, 40));
    }

    [Test]
    public void CountActiveSlots_OverCapacity_ClampsToSlotCount()
    {
        Assert.AreEqual(40, GrinderPileView.CountActiveSlots(150, 100, 40));
    }

    [Test]
    public void CountActiveSlots_ZeroCapacity_ReturnsZero()
    {
        Assert.AreEqual(0, GrinderPileView.CountActiveSlots(5, 0, 40));
    }
}
