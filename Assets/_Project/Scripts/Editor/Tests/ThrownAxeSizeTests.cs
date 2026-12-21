using NUnit.Framework;

public class ThrownAxeSizeTests
{
    [Test]
    public void Radius_FollowsAttackRadius_ButNotBelowBase()
    {
        Assert.AreEqual(1.2f, ThrownAxeSize.Radius(1.2f, 0.35f), 1e-5f);
        Assert.AreEqual(7f, ThrownAxeSize.Radius(1.2f, 7f), 1e-5f);
    }

    [Test]
    public void Scale_GrowsWithRadius_AndStopsAtMax()
    {
        Assert.AreEqual(1f, ThrownAxeSize.Scale(1.2f, 1.2f, 4f), 1e-5f);
        Assert.AreEqual(2f, ThrownAxeSize.Scale(1.2f, 2.4f, 4f), 1e-5f);
        Assert.AreEqual(4f, ThrownAxeSize.Scale(1.2f, 18f, 4f), 1e-5f);
    }
}
