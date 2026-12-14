using NUnit.Framework;
using UnityEngine;

// 안개 경계 알림: 다가오는 순간에만 한 번. 벽에 붙어 있는 동안 계속 띄우지 않는다.
public class WorldTreeGateTests
{
    private static readonly Vector3 TREE = new(0f, 0f, 1412.5f);
    private static readonly Vector3 NEAR = new(0f, 0f, 1250f);
    private static readonly Vector3 FAR = Vector3.zero;

    private WorldTreeGate _gate;

    [SetUp]
    public void SetUp() => _gate = new WorldTreeGate(150f, 40f);

    [Test]
    public void Check_TrueOnEnter()
    {
        Assert.IsFalse(_gate.Check(FAR, TREE, 10));
        Assert.IsTrue(_gate.Check(NEAR, TREE, 10));
    }

    [Test]
    public void Check_FalseWhileStaying()
    {
        Assert.IsTrue(_gate.Check(NEAR, TREE, 10));
        Assert.IsFalse(_gate.Check(NEAR, TREE, 10));
    }

    [Test]
    public void Check_TrueAgainAfterLeaving()
    {
        Assert.IsTrue(_gate.Check(NEAR, TREE, 10));
        Assert.IsFalse(_gate.Check(FAR, TREE, 10));
        Assert.IsTrue(_gate.Check(NEAR, TREE, 10));
    }

    [Test]
    public void Check_FalseWhenNoTreesLeft() => Assert.IsFalse(_gate.Check(NEAR, TREE, 0));
}
