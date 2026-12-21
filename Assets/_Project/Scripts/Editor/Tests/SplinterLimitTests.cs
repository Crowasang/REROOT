using NUnit.Framework;

public class SplinterLimitTests
{
    [Test]
    public void MaxHits_RoundsAndNeverBelowOne()
    {
        Assert.AreEqual(1000, SplinterLimit.MaxHits(999.6f));
        Assert.AreEqual(1, SplinterLimit.MaxHits(0f));
    }
}
