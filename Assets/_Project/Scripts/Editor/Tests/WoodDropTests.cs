using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 쓰러진 나무의 목재를 조각으로 나누는 계산.
public class WoodDropTests
{
    [Test]
    public void Split_RemainderInLastChunk()
    {
        var _r = new List<int>();
        WoodDrop.Split(12, 5, 0, _r);
        CollectionAssert.AreEqual(new[] { 5, 5, 2 }, _r);
    }

    [Test]
    public void Split_Zero_NoChunks()
    {
        var _r = new List<int>();
        WoodDrop.Split(0, 5, 0, _r);
        Assert.AreEqual(0, _r.Count);
    }

    [Test]
    public void Split_Exact_NoRemainder()
    {
        var _r = new List<int>();
        WoodDrop.Split(10, 5, 0, _r);
        CollectionAssert.AreEqual(new[] { 5, 5 }, _r);
    }

    [Test]
    public void Split_LessThanOneChunk_OneSmallChunk()
    {
        var _r = new List<int>();
        WoodDrop.Split(3, 5, 0, _r);
        CollectionAssert.AreEqual(new[] { 3 }, _r);
    }

    [Test]
    public void Split_ClearsPreviousResults()
    {
        var _r = new List<int> { 99 };
        WoodDrop.Split(5, 5, 0, _r);
        CollectionAssert.AreEqual(new[] { 5 }, _r);
    }

    // 큰 가방을 떨굴 때 조각이 수천 개가 되어 끊기고, 바닥 한도에 걸려 대부분 사라지던 버그
    [Test]
    public void Split_OverMaxChunks_GrowsChunksAndKeepsAllWood()
    {
        var _r = new List<int>();
        WoodDrop.Split(47950, 5, 30, _r);

        Assert.LessOrEqual(_r.Count, 30);
        Assert.AreEqual(47950, _r.Sum());
    }

    [Test]
    public void Split_UnderMaxChunks_KeepsChunkSize()
    {
        var _r = new List<int>();
        WoodDrop.Split(12, 5, 30, _r);
        CollectionAssert.AreEqual(new[] { 5, 5, 2 }, _r);
    }

    [Test]
    public void Split_NonPositiveChunkSize_NoInfiniteLoop()
    {
        var _r = new List<int>();
        WoodDrop.Split(7, 0, 0, _r);
        CollectionAssert.AreEqual(new[] { 7 }, _r);
    }
}
