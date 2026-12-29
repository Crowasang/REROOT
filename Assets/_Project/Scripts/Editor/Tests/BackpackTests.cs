using NUnit.Framework;

// 플레이어 개인 가방(목재 담기·꺼내기) 계산.
public class BackpackTests
{
    [Test]
    public void TryAdd_PartialWhenAlmostFull()
    {
        var _b = new Backpack(20);
        _b.TryAdd(16);
        Assert.AreEqual(4, _b.TryAdd(10));
        Assert.IsTrue(_b.IsFull);
    }

    [Test]
    public void TryAdd_ZeroWhenFull()
    {
        var _b = new Backpack(5);
        _b.TryAdd(5);
        Assert.AreEqual(0, _b.TryAdd(3));
    }

    [Test]
    public void TakeAll_Empties()
    {
        var _b = new Backpack(20);
        _b.TryAdd(7);
        Assert.AreEqual(7, _b.TakeAll());
        Assert.AreEqual(0, _b.Count);
    }

    [Test]
    public void Take_NeverMoreThanCount()
    {
        var _b = new Backpack(20);
        _b.TryAdd(3);
        Assert.AreEqual(3, _b.Take(10));
        Assert.AreEqual(0, _b.Count);
    }

    [Test]
    public void Take_Partial()
    {
        var _b = new Backpack(20);
        _b.TryAdd(10);
        Assert.AreEqual(4, _b.Take(4));
        Assert.AreEqual(6, _b.Count);
    }

    [Test]
    public void NegativeAdd_Ignored()
    {
        var _b = new Backpack(20);
        Assert.AreEqual(0, _b.TryAdd(-5));
        Assert.AreEqual(0, _b.Count);
    }

    [Test]
    public void NegativeTake_Ignored()
    {
        var _b = new Backpack(20);
        _b.TryAdd(5);
        Assert.AreEqual(0, _b.Take(-3));
        Assert.AreEqual(5, _b.Count);
    }

    [Test]
    public void SetCapacity_ShrinkBelowCount_KeepsWood()
    {
        var _b = new Backpack(20);
        _b.TryAdd(15);
        _b.SetCapacity(10);
        Assert.AreEqual(15, _b.Count);
        Assert.IsTrue(_b.IsFull);
        Assert.AreEqual(0, _b.TryAdd(1));
    }

    [Test]
    public void AddAll_OverCapacity_KeepsEverythingAndIsFull()
    {
        Backpack _b = new(10);
        _b.TryAdd(8);

        Assert.AreEqual(5, _b.AddAll(5));
        Assert.AreEqual(13, _b.Count);
        Assert.IsTrue(_b.IsFull);
    }

    [Test]
    public void AddAll_Negative_Ignored()
    {
        Backpack _b = new(10);

        Assert.AreEqual(0, _b.AddAll(-3));
        Assert.AreEqual(0, _b.Count);
    }
}
