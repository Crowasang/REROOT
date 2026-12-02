using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 번개 대상: 반경 안의 후보 중 가까운 순으로 최대 개수까지 고른다.
public class LightningTargetsTests
{
    private readonly List<int> _results = new();

    [Test]
    public void Chain_EachStruckJumpsToNearestUnstruckNeighbor()
    {
        var _candidates = new List<Vector3>
        {
            new(0f, 0f, 0f),   // 0: 맞음
            new(10f, 0f, 0f),  // 1: 맞음
            new(1f, 0f, 0f),   // 2: 0번 옆
            new(2f, 0f, 0f),   // 3: 0번에서 더 멂
            new(10f, 0f, 1.5f), // 4: 1번 옆
        };
        var _struck = new List<int> { 0, 1 };
        var _from = new List<int>();

        LightningTargets.PickChain(_candidates, _struck, 3f, _results, _from);

        CollectionAssert.AreEqual(new[] { 2, 4 }, _results);
        CollectionAssert.AreEqual(new[] { 0, 1 }, _from);
    }

    [Test]
    public void Chain_SkipsAlreadyHitAndOutOfRange()
    {
        var _candidates = new List<Vector3>
        {
            new(0f, 0f, 0f),  // 0: 맞음
            new(1f, 0f, 0f),  // 1: 맞음(옆이지만 이미 맞았다)
            new(9f, 0f, 0f),  // 2: 너무 멂
        };
        var _struck = new List<int> { 0, 1 };
        var _from = new List<int>();

        LightningTargets.PickChain(_candidates, _struck, 3f, _results, _from);

        Assert.IsEmpty(_results);
    }

    [Test]
    public void Chain_TwoStruckDoNotShareOneNeighbor()
    {
        var _candidates = new List<Vector3>
        {
            new(0f, 0f, 0f),  // 0: 맞음
            new(2f, 0f, 0f),  // 1: 맞음
            new(1f, 0f, 0f),  // 2: 둘 다의 이웃
        };
        var _struck = new List<int> { 0, 1 };
        var _from = new List<int>();

        LightningTargets.PickChain(_candidates, _struck, 3f, _results, _from);

        CollectionAssert.AreEqual(new[] { 2 }, _results);
    }

    [Test]
    public void PicksNearestWithinRadius()
    {
        var _candidates = new List<Vector3>
        {
            new(4f, 0f, 0f),   // 0: 거리 4
            new(1f, 0f, 0f),   // 1: 거리 1
            new(9f, 0f, 0f),   // 2: 반경 밖
            new(0f, 0f, 2f),   // 3: 거리 2
        };

        LightningTargets.Pick(_candidates, Vector3.zero, 5f, 5, _results);

        CollectionAssert.AreEqual(new[] { 1, 3, 0 }, _results);
    }

    [Test]
    public void StopsAtMaxCount()
    {
        var _candidates = new List<Vector3> { new(1f, 0f, 0f), new(2f, 0f, 0f), new(3f, 0f, 0f) };

        LightningTargets.Pick(_candidates, Vector3.zero, 10f, 2, _results);

        CollectionAssert.AreEqual(new[] { 0, 1 }, _results);
    }

    [Test]
    public void IgnoresHeight()
    {
        // 바닥 거리로만 잰다(나무 높이는 상관없다).
        var _candidates = new List<Vector3> { new(1f, 50f, 0f) };

        LightningTargets.Pick(_candidates, Vector3.zero, 2f, 5, _results);

        CollectionAssert.AreEqual(new[] { 0 }, _results);
    }

    [Test]
    public void NoneInRange_Empty()
    {
        var _candidates = new List<Vector3> { new(10f, 0f, 0f) };

        LightningTargets.Pick(_candidates, Vector3.zero, 5f, 5, _results);

        CollectionAssert.IsEmpty(_results);
    }
}
