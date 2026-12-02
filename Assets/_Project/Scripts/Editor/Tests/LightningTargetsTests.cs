using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 번개 대상: 반경 안의 후보 중 가까운 순으로 최대 개수까지 고른다.
public class LightningTargetsTests
{
    private readonly List<int> _results = new();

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
