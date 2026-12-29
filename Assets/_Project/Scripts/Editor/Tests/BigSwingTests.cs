using NUnit.Framework;

public class BigSwingTests
{
    [Test]
    public void Radius_NormalSwing_StaysTheSame()
    {
        Assert.AreEqual(3f, BigSwing.Radius(3f, 4f, false), 1e-5f);
    }

    [Test]
    public void Radius_BigSwing_GrowsAreaByMultiplier()
    {
        Assert.AreEqual(6f, BigSwing.Radius(3f, 4f, true), 1e-5f);
    }

    [Test]
    public void Radius_MultiplierBelowOne_NeverShrinks()
    {
        Assert.AreEqual(3f, BigSwing.Radius(3f, 0.5f, true), 1e-5f);
    }
}
