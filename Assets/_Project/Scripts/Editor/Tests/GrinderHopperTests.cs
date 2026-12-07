using NUnit.Framework;

// 분쇄기 안(투입구): 넣은 목재를 용량까지만 받고, 넘친 양은 넣은 쪽(가방)에 남긴다.
public class GrinderHopperTests
{
    [Test]
    public void Add_UnderCapacity_StoresAll()
    {
        GrinderHopper _hopper = new(10);

        Assert.AreEqual(4, _hopper.Add(4));
        Assert.AreEqual(4, _hopper.Stored);
    }

    [Test]
    public void Add_OverCapacity_ReturnsAccepted()
    {
        GrinderHopper _hopper = new(10);
        _hopper.Add(7);

        Assert.AreEqual(3, _hopper.Add(7));
        Assert.AreEqual(10, _hopper.Stored);
        Assert.AreEqual(0, _hopper.FreeSpace);
    }

    [Test]
    public void Add_NonPositive_ReturnsZero()
    {
        GrinderHopper _hopper = new(10);

        Assert.AreEqual(0, _hopper.Add(0));
        Assert.AreEqual(0, _hopper.Add(-3));
        Assert.AreEqual(0, _hopper.Stored);
    }

    [Test]
    public void Take_MoreThanStored_ReturnsStored()
    {
        GrinderHopper _hopper = new(10);
        _hopper.Add(5);

        Assert.AreEqual(5, _hopper.Take(8));
        Assert.AreEqual(0, _hopper.Stored);
    }

    [Test]
    public void Take_NonPositive_ReturnsZero()
    {
        GrinderHopper _hopper = new(10);
        _hopper.Add(5);

        Assert.AreEqual(0, _hopper.Take(-1));
        Assert.AreEqual(5, _hopper.Stored);
    }

    [Test]
    public void SetCapacity_Smaller_KeepsStored()
    {
        GrinderHopper _hopper = new(10);
        _hopper.Add(10);

        _hopper.SetCapacity(4);

        Assert.AreEqual(10, _hopper.Stored);
        Assert.AreEqual(0, _hopper.FreeSpace);
        Assert.AreEqual(0, _hopper.Add(1));
    }

    [Test]
    public void Clear_EmptiesStored()
    {
        GrinderHopper _hopper = new(10);
        _hopper.Add(6);

        _hopper.Clear();

        Assert.AreEqual(0, _hopper.Stored);
        Assert.AreEqual(10, _hopper.FreeSpace);
    }
}
