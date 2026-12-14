using NUnit.Framework;
using UnityEngine;

// 세계수 구역: 안개 반지름 안(수평 거리)이면 강화·스킬 없이 기본 도끼.
public class WorldTreeZoneTests
{
    private static readonly Vector3 TREE = new(0f, 0f, 1401.25f);
    private const float RADIUS = 150f;

    [Test]
    public void IsInside_NearTree_True()
    {
        Assert.IsTrue(WorldTreeZone.IsInside(new Vector3(0f, 0f, 1300f), TREE, RADIUS));
    }

    [Test]
    public void IsInside_ForestEdge_False()
    {
        Assert.IsFalse(WorldTreeZone.IsInside(new Vector3(0f, 0f, 1250f), TREE, RADIUS));
    }

    [Test]
    public void IsInside_IgnoresHeight_True()
    {
        Assert.IsTrue(WorldTreeZone.IsInside(new Vector3(0f, 80f, 1300f), TREE, RADIUS));
    }

    [Test]
    public void IsInside_ZoneCorner_False()
    {
        Assert.IsFalse(WorldTreeZone.IsInside(new Vector3(155f, 0f, 1270f), TREE, RADIUS));
    }

    [Test]
    public void IsPlain_PlayingNearWall_False()
    {
        // 숲 북쪽 끝 너머 벽 앞(원 안이지만 아직 베는 중)
        Assert.IsFalse(WorldTreeZone.IsPlain(new Vector3(0f, 0f, 1255f), TREE, RADIUS, CoopRunState.Playing));
    }

    [Test]
    public void IsPlain_ClearedInside_True()
    {
        Assert.IsTrue(WorldTreeZone.IsPlain(new Vector3(0f, 0f, 1300f), TREE, RADIUS, CoopRunState.Cleared));
    }

    [Test]
    public void IsPlain_EndedInside_True()
    {
        Assert.IsTrue(WorldTreeZone.IsPlain(new Vector3(0f, 0f, 1300f), TREE, RADIUS, CoopRunState.Ended));
    }

    [Test]
    public void IsPlain_ClearedOutside_False()
    {
        Assert.IsFalse(WorldTreeZone.IsPlain(new Vector3(0f, 0f, 1200f), TREE, RADIUS, CoopRunState.Cleared));
    }

    [Test]
    public void HitsMark_WithinRadius_True()
    {
        Vector3 _mark = new(0f, 1.5f, 1343f);

        Assert.IsTrue(WorldTreeZone.HitsMark(new Vector3(1f, 1.5f, 1340.5f), _mark, 3f));
    }

    [Test]
    public void HitsMark_OtherSideOfTrunk_False()
    {
        Vector3 _mark = new(0f, 1.5f, 1343f);

        Assert.IsFalse(WorldTreeZone.HitsMark(new Vector3(30f, 1.5f, 1345f), _mark, 3f));
    }
}
