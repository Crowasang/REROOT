using NUnit.Framework;
using UnityEngine;

// 길을 여는 도끼: 앞으로 뻗은 네모난 길 안의 나무만, 길을 따라 잰 거리로 고른다.
public class GiantAxeLaneTests
{
    private static GiantAxeLane Lane(Vector3 _forward)
    {
        Assert.IsTrue(GiantAxeLane.TryCreate(new Vector3(10f, 1f, 10f), _forward, 20f, 4f, out GiantAxeLane _lane));
        return _lane;
    }

    [Test]
    public void Contains_OnlyInsideLengthAndWidth()
    {
        GiantAxeLane _lane = Lane(Vector3.forward);

        Assert.IsTrue(_lane.Contains(new Vector3(10f, 0f, 29.9f), 0f));
        Assert.IsTrue(_lane.Contains(new Vector3(11.9f, 0f, 20f), 0f));
        Assert.IsFalse(_lane.Contains(new Vector3(10f, 0f, 30.1f), 0f), "길 끝 너머");
        Assert.IsFalse(_lane.Contains(new Vector3(12.1f, 0f, 20f), 0f), "길 옆");
        Assert.IsFalse(_lane.Contains(new Vector3(10f, 0f, 10f - GiantAxeLane.BACK - 0.1f), 0f), "등 뒤");
    }

    // 나무에 바짝 붙어 쓰면 어깨 옆 줄기가 몸 중심선보다 살짝 뒤에 있다. 이런 나무가 코앞에 남으면 안 베인 것처럼 보인다.
    [Test]
    public void Contains_TreeTouchingCaster_IsCut()
    {
        GiantAxeLane _lane = Lane(Vector3.forward);

        Assert.IsTrue(_lane.Contains(new Vector3(11.5f, 0f, 9.5f), 0f));
    }

    // 휘두르기처럼 줄기가 길에 닿기만 하면 벤다.
    [Test]
    public void Contains_TrunkReachingIntoLane_IsCut()
    {
        GiantAxeLane _lane = Lane(Vector3.forward);

        Assert.IsTrue(_lane.Contains(new Vector3(12.6f, 0f, 12f), 0.7f));
        Assert.IsFalse(_lane.Contains(new Vector3(12.8f, 0f, 12f), 0.7f));
    }

    [Test]
    public void Along_MeasuresGroundDistanceFromCaster()
    {
        Assert.AreEqual(7f, Lane(Vector3.right).Along(new Vector3(17f, 5f, 11f)), 0.001f);
    }

    [Test]
    public void TryCreate_LookingDown_KeepsFullLength()
    {
        GiantAxeLane _lane = Lane(new Vector3(0f, -0.9f, 0.1f));

        Assert.AreEqual(1f, _lane.Forward.magnitude, 0.001f);
        Assert.AreEqual(0f, _lane.Forward.y, 0.001f);
        Assert.IsTrue(_lane.Contains(new Vector3(10f, 0f, 29f), 0f));
    }

    [Test]
    public void QueryCircle_CoversLaneCorners()
    {
        GiantAxeLane _lane = Lane(Vector3.forward);

        Assert.LessOrEqual(Vector3.Distance(_lane.Middle, new Vector3(12f, _lane.Middle.y, 30f)), _lane.QueryRadius);
        Assert.LessOrEqual(Vector3.Distance(_lane.Middle, new Vector3(12f, _lane.Middle.y, 10f - GiantAxeLane.BACK)), _lane.QueryRadius);
    }

    [Test]
    public void TryCreate_BadDirectionOrLockedLength_Fails()
    {
        Assert.IsFalse(GiantAxeLane.TryCreate(Vector3.zero, Vector3.up, 20f, 4f, out _));
        Assert.IsFalse(GiantAxeLane.TryCreate(Vector3.zero, new Vector3(float.NaN, 0f, 1f), 20f, 4f, out _));
        Assert.IsFalse(GiantAxeLane.TryCreate(Vector3.zero, new Vector3(float.PositiveInfinity, 0f, 1f), 20f, 4f, out _));
        Assert.IsFalse(GiantAxeLane.TryCreate(Vector3.zero, Vector3.forward, 0f, 4f, out _));
    }
}
