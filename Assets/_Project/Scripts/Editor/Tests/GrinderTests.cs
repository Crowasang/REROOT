using NUnit.Framework;

public class GrinderTests
{
    [Test]
    public void FourPerSecond_QuarterSecondTicks_GrindsOneEach()
    {
        var _g = new Grinder(4f);
        int _sum = 0;
        for (int _i = 0; _i < 4; _i++) _sum += _g.Tick(0.25f, 100);
        Assert.AreEqual(4, _sum);
    }

    [Test]
    public void Fractions_Accumulate()
    {
        var _g = new Grinder(1f);
        Assert.AreEqual(0, _g.Tick(0.6f, 10));
        Assert.AreEqual(1, _g.Tick(0.6f, 10));
    }

    [Test]
    public void NeverExceedsAvailable()
    {
        var _g = new Grinder(100f);
        Assert.AreEqual(3, _g.Tick(1f, 3));
    }

    [Test]
    public void Stop_DropsCarry()
    {
        var _g = new Grinder(1f);
        _g.Tick(0.9f, 10);
        _g.Stop();
        Assert.AreEqual(0, _g.Tick(0.2f, 10));
    }

    [Test]
    public void CappedByAvailable_DoesNotKeepSurplusCarry()
    {
        var _g = new Grinder(100f);
        Assert.AreEqual(3, _g.Tick(1f, 3));
        Assert.LessOrEqual(_g.Tick(0.001f, 100), 1);
    }

    [Test]
    public void Empty_NoGrindAndNoCarry()
    {
        var _g = new Grinder(1f);
        Assert.AreEqual(0, _g.Tick(5f, 0));
        Assert.AreEqual(0, _g.Tick(0.5f, 10));
    }

    [Test]
    public void SetWoodPerSecond_ChangesRateFromNextTick()
    {
        var _g = new Grinder(1f);
        _g.SetWoodPerSecond(8f);
        Assert.AreEqual(2, _g.Tick(0.25f, 100));
    }

    [Test]
    public void SetWoodPerSecond_NegativeBecomesZero()
    {
        var _g = new Grinder(4f);
        _g.SetWoodPerSecond(-3f);
        Assert.AreEqual(0, _g.Tick(10f, 100));
    }
}
