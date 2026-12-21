using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// 정화의 물결: 고리가 지나간 나무만, 가까운 것부터, 틱당 상한만큼. 넘친 것은 다음 틱에 나온다.
public class CleansingWaveQueueTests
{
    private readonly List<int> _results = new();
    private CleansingWaveQueue _queue;

    // 번호 = 중심에서의 거리(m)
    private void Begin(params int[] _distances)
    {
        _queue = new CleansingWaveQueue();
        _queue.Begin(Vector3.zero, _distances, _index => new Vector3(_index, 0f, 0f));
    }

    [Test]
    public void Take_OnlyInsideRing()
    {
        Begin(10, 50, 70);

        Assert.AreEqual(1, _queue.Take(1f, 80f, 2f, 100, _results));
        CollectionAssert.AreEqual(new[] { 10 }, _results);
        Assert.IsFalse(_queue.IsDone);
    }

    [Test]
    public void Take_NearestFirst_CappedPerTick()
    {
        Begin(5, 1, 3, 4);

        _queue.Take(2f, 80f, 2f, 2, _results);
        CollectionAssert.AreEqual(new[] { 1, 3 }, _results);
        _queue.Take(2f, 80f, 2f, 2, _results);
        CollectionAssert.AreEqual(new[] { 4, 5 }, _results);
        Assert.IsTrue(_queue.IsDone);
    }

    [Test]
    public void Take_LeftoverCarriesToNextTick()
    {
        Begin(Enumerable.Repeat(1, 100).ToArray());

        Assert.AreEqual(60, _queue.Take(2f, 80f, 2f, 60, _results));
        Assert.AreEqual(40, _queue.Take(2f, 80f, 2f, 60, _results));
        Assert.IsTrue(_queue.IsDone);
    }

    [Test]
    public void Take_AfterFullExpand_IncludesTreesJustOutsideRadius()
    {
        Begin(81);

        Assert.AreEqual(1, _queue.Take(2f, 80f, 2f, 60, _results));
    }

    [Test]
    public void Take_NothingAfterDone()
    {
        Begin(1);
        _queue.Take(2f, 80f, 2f, 60, _results);

        Assert.AreEqual(0, _queue.Take(3f, 80f, 2f, 60, _results));
        CollectionAssert.IsEmpty(_results);
    }

    [Test]
    public void Clear_EmptiesQueue()
    {
        Begin(1, 2);
        _queue.Clear();

        Assert.IsTrue(_queue.IsDone);
        Assert.AreEqual(0, _queue.Take(2f, 80f, 2f, 60, _results));
    }
}
