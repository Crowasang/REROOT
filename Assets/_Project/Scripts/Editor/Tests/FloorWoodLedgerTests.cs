using NUnit.Framework;

// 바닥 목재 조각 수 한도. 넘치면 가장 오래된 것부터 사라진다.
public class FloorWoodLedgerTests
{
    [Test]
    public void OverLimit_ReturnsOldest()
    {
        var _l = new FloorWoodLedger(2);
        Assert.IsNull(_l.Add(1));
        Assert.IsNull(_l.Add(2));
        Assert.AreEqual(1UL, _l.Add(3));
    }

    [Test]
    public void Removed_NotEvictedLater()
    {
        var _l = new FloorWoodLedger(2);
        _l.Add(1);
        _l.Add(2);
        _l.Remove(1);
        Assert.IsNull(_l.Add(3));
    }

    [Test]
    public void Evicted_IsGone_NextEvictionIsNextOldest()
    {
        var _l = new FloorWoodLedger(2);
        _l.Add(1);
        _l.Add(2);
        _l.Add(3);
        Assert.AreEqual(2UL, _l.Add(4));
    }

    [Test]
    public void Remove_Unknown_IsIgnored()
    {
        var _l = new FloorWoodLedger(1);
        _l.Add(1);
        _l.Remove(42);
        Assert.AreEqual(1UL, _l.Add(2));
    }

    [Test]
    public void Remove_Middle_KeepsOrderOfOthers()
    {
        var _l = new FloorWoodLedger(3);
        _l.Add(1);
        _l.Add(2);
        _l.Add(3);
        _l.Remove(2);
        Assert.IsNull(_l.Add(4));
        Assert.AreEqual(1UL, _l.Add(5));
        Assert.AreEqual(3UL, _l.Add(6));
    }

    [Test]
    public void Count_TracksTrackedChunks()
    {
        var _l = new FloorWoodLedger(5);
        _l.Add(1);
        _l.Add(2);
        _l.Remove(1);
        Assert.AreEqual(1, _l.Count);
    }

    [Test]
    public void TakeAll_CopiesIdsAndClears()
    {
        var _l = new FloorWoodLedger(5);
        _l.Add(1);
        _l.Add(2);
        var _ids = new System.Collections.Generic.List<ulong> { 99 };

        _l.TakeAll(_ids);

        CollectionAssert.AreEqual(new ulong[] { 1, 2 }, _ids);
        Assert.AreEqual(0, _l.Count);
    }
}
