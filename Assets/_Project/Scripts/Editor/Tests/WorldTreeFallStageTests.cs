using NUnit.Framework;
using UnityEngine;

// 세계수가 쓰러지는 장면의 자리: 마지막에 친 사람 쪽에서 찍고, 화면 오른쪽으로 쓰러진다.
public class WorldTreeFallStageTests
{
    private static readonly Vector3 TREE = new(0f, 0f, 1400f);

    private WorldTreeSettings _settings;

    [SetUp]
    public void SetUp()
    {
        _settings = ScriptableObject.CreateInstance<WorldTreeSettings>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_settings);
    }

    [Test]
    public void Side_PointsFromTreeToPlanter_Flat()
    {
        Vector3 _side = WorldTreeFallStage.Side(TREE, TREE + new Vector3(30f, 8f, 0f));

        Assert.Less(Vector3.Distance(Vector3.right, _side), 1e-4f);
    }

    // 친 사람이 나갔거나 나무 한가운데면 숲 쪽(남쪽)에서 찍는다.
    [Test]
    public void Side_NoDirection_FallsBackToForestSide()
    {
        Assert.Less(Vector3.Distance(Vector3.back, WorldTreeFallStage.Side(TREE, TREE)), 1e-4f);
        Assert.Less(Vector3.Distance(Vector3.back, WorldTreeFallStage.Side(TREE, null)), 1e-4f);
    }

    [Test]
    public void FallDirection_IsRightOfCamera_NeverTowardPlayers()
    {
        for (int _degrees = 0; _degrees < 360; _degrees += 45)
        {
            Vector3 _side = Quaternion.Euler(0f, _degrees, 0f) * Vector3.back;
            Vector3 _fall = WorldTreeFallStage.FallDirection(_side);
            Vector3 _cameraRight = Vector3.Cross(Vector3.up, -_side);

            Assert.Less(Vector3.Distance(_cameraRight, _fall), 1e-4f);
            Assert.AreEqual(0f, Vector3.Dot(_fall, _side), 1e-4f, "친 사람 쪽으로 쓰러지지 않는다");
        }
    }

    [Test]
    public void Tilt_LeansTopTowardFallDirection()
    {
        Vector3 _top = WorldTreeFallStage.Tilt(Vector3.right, 60f) * Vector3.up;

        Assert.Greater(_top.x, 0.8f);
        Assert.AreEqual(0.5f, _top.y, 1e-3f);
        Assert.AreEqual(0f, _top.z, 1e-4f);
    }

    // 카메라는 뒤로 빠지기만 하고, 세계수 땅(반지름 160m) 끝을 넘지 않는다.
    [Test]
    public void Camera_PullsBackInsideZone()
    {
        Vector3 _start = WorldTreeFallStage.CameraPosition(TREE, Vector3.back, 0f, _settings) - TREE;
        Vector3 _end = WorldTreeFallStage.CameraPosition(TREE, Vector3.back, 1f, _settings) - TREE;

        Assert.Less(_end.z, _start.z);
        Assert.Greater(_start.y, 1f);
        Assert.LessOrEqual(new Vector2(_end.x, _end.z).magnitude, 160f);
    }

    [Test]
    public void CameraLook_FollowsTreeDownToTheRight()
    {
        Vector3 _standing = WorldTreeFallStage.CameraLook(TREE, Vector3.back, 0f, _settings) - TREE;
        Vector3 _fallen = WorldTreeFallStage.CameraLook(TREE, Vector3.back, 1f, _settings) - TREE;

        Assert.AreEqual(0f, _standing.x, 1e-3f);
        Assert.Greater(_fallen.x, 5f);
        Assert.Less(_fallen.y, _standing.y);
    }
}
