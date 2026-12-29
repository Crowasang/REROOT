using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 황금 통나무: 휘둘러 벤 목재의 골드에 배수를 곱해 바로 준다. 자리는 겨눈 곳에서 가장 가까운 벤 나무.
public class GoldenLogTests
{
    [Test]
    public void Gold_MultipliesWoodValue()
    {
        // 3그루 × 목재 10 × 목재당 2골드 × 5배
        Assert.AreEqual(300L, GoldenLog.Gold(3, 10, 2f, 5f));
    }

    [Test]
    public void Gold_NoTrees_Zero()
    {
        Assert.AreEqual(0L, GoldenLog.Gold(0, 10, 2f, 5f));
    }

    [Test]
    public void Gold_SmallValue_AtLeastOne()
    {
        Assert.AreEqual(1L, GoldenLog.Gold(1, 1, 0.1f, 1f));
    }

    [Test]
    public void Gold_LateGame_DoesNotOverflowInt()
    {
        Assert.AreEqual(5_000_000_000L, GoldenLog.Gold(1000, 10_000, 100f, 5f));
    }

    [Test]
    public void Nearest_PicksClosestToPoint()
    {
        List<Vector3> _felled = new() { new(10f, 0f, 0f), new(2f, 0f, 1f), new(-6f, 0f, 0f) };
        Assert.AreEqual(new Vector3(2f, 0f, 1f), GoldenLog.Nearest(_felled, Vector3.zero));
    }
}
