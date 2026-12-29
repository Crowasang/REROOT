using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 번개 대상: 휘두른 범위 바깥 고리에서 앞쪽·가까운 순으로, 서로 띄워서 최대 개수까지 고른다.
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
    public void Outside_SkipsAlreadySweptAndTooFar()
    {
        var _candidates = new List<Vector3>
        {
            new(0f, 0f, 4f),   // 0: 이미 휘두른 범위 안
            new(0f, 0f, 12f),  // 1: 바깥 고리
            new(0f, 0f, 30f),  // 2: 너무 멂
        };

        LightningTargets.PickOutside(_candidates, Vector3.zero, Vector3.forward, 10f, 20f, 0f, 5, _results);

        CollectionAssert.AreEqual(new[] { 1 }, _results);
    }

    [Test]
    public void Outside_FrontFirstThenNearest()
    {
        var _candidates = new List<Vector3>
        {
            new(0f, 0f, -11f), // 0: 뒤(가장 가까움)
            new(0f, 0f, 15f),  // 1: 앞, 멂
            new(3f, 0f, 11f),  // 2: 앞, 가까움
        };

        LightningTargets.PickOutside(_candidates, Vector3.zero, Vector3.forward, 10f, 20f, 0f, 5, _results);

        CollectionAssert.AreEqual(new[] { 2, 1, 0 }, _results);
    }

    [Test]
    public void Outside_KeepsSpacingBetweenBolts()
    {
        var _candidates = new List<Vector3>
        {
            new(0f, 0f, 11f),
            new(2f, 0f, 11f),  // 1: 0번 번개가 덮는 자리
            new(8f, 0f, 11f),
        };

        LightningTargets.PickOutside(_candidates, Vector3.zero, Vector3.forward, 10f, 20f, 5f, 5, _results);

        CollectionAssert.AreEqual(new[] { 0, 2 }, _results);
    }

    [Test]
    public void Outside_StopsAtMaxCount()
    {
        var _candidates = new List<Vector3> { new(0f, 0f, 11f), new(0f, 0f, 12f), new(0f, 0f, 13f) };

        LightningTargets.PickOutside(_candidates, Vector3.zero, Vector3.forward, 10f, 20f, 0f, 2, _results);

        CollectionAssert.AreEqual(new[] { 0, 1 }, _results);
    }

    [Test]
    public void Outside_IgnoresHeight()
    {
        // 바닥 거리로만 잰다(나무 높이는 상관없다).
        var _candidates = new List<Vector3> { new(0f, 50f, 11f) };

        LightningTargets.PickOutside(_candidates, Vector3.zero, Vector3.forward, 10f, 20f, 0f, 5, _results);

        CollectionAssert.AreEqual(new[] { 0 }, _results);
    }
}
