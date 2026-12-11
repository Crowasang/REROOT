using NUnit.Framework;

public class FinalSweepTests
{
    [Test]
    public void SendsWoodToGrinder_OnlyAfterFinalUpgrade()
    {
        Assert.IsFalse(FinalSweep.SendsWoodToGrinder(0f));
        Assert.IsTrue(FinalSweep.SendsWoodToGrinder(1f));
    }

    [Test]
    public void BlocksSwing_WhenBagFull_UnlessWoodGoesToGrinder()
    {
        Assert.IsTrue(FinalSweep.BlocksSwing(true, 0f));
        Assert.IsFalse(FinalSweep.BlocksSwing(true, 1f));
        Assert.IsFalse(FinalSweep.BlocksSwing(false, 0f));
    }

    [Test]
    public void MaxHits_RoundsAndNeverBelowOne()
    {
        Assert.AreEqual(1000, FinalSweep.MaxHits(999.6f));
        Assert.AreEqual(1, FinalSweep.MaxHits(0f));
    }
}
