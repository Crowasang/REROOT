using NUnit.Framework;
using UnityEngine;

// 세계수 자리: 숲 북쪽 끝에서 안개 반지름만큼 더 간 곳. 알림 거리: 수평 거리로만 잰다.
public class WorldTreeMathTests
{
    private static readonly Vector3 TREE = new(0f, 0f, 1412.5f);

    [Test]
    public void PositionFor_NorthBeyondEdge()
    {
        Bounds _area = new(Vector3.zero, new Vector3(2525f, 0f, 2525f));

        Assert.AreEqual(TREE, WorldTreeMath.PositionFor(_area, 150f));
    }

    [Test]
    public void PositionFor_FollowsForestCenterX()
    {
        Bounds _area = new(new Vector3(100f, 0f, 0f), new Vector3(2525f, 0f, 2525f));

        Assert.AreEqual(new Vector3(100f, 0f, 1412.5f), WorldTreeMath.PositionFor(_area, 150f));
    }

    [Test]
    public void IsNear_InsideWarn() => Assert.IsTrue(WorldTreeMath.IsNear(new Vector3(0f, 2f, 1230f), TREE, 150f, 40f));

    [Test]
    public void IsNear_FarAway() => Assert.IsFalse(WorldTreeMath.IsNear(Vector3.zero, TREE, 150f, 40f));

    [Test]
    public void IsNear_IgnoresHeight() => Assert.IsTrue(WorldTreeMath.IsNear(new Vector3(0f, 500f, 1300f), TREE, 150f, 40f));
}
