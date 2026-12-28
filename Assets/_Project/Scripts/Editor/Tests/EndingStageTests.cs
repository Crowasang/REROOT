using NUnit.Framework;
using UnityEngine;

// 엔딩 연출 자리: 심는 자리, 심는 사람 출발 자리, 지켜보는 사람 자리, 카메라, 물결 끝 반지름
public class EndingStageTests
{
    private EndingSettings _settings;
    private static readonly Vector3 GRINDER = new(0f, 0f, 0f);
    private static readonly Vector3 GRINDER_FRONT = Vector3.back;

    [SetUp]
    public void SetUp()
    {
        _settings = ScriptableObject.CreateInstance<EndingSettings>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_settings);
    }

    // 연출 도중 다시 들어온 사람은 남이 서 있는 자리를 피해 빈자리에 선다.
    [Test]
    public void FreeWatcherIndex_SkipsTakenSpots()
    {
        Vector3 _plant = EndingStage.PlantPoint(GRINDER, GRINDER_FRONT, _settings);
        Vector3[] _others =
        {
            EndingStage.WatcherSpot(_plant, GRINDER_FRONT, 1, _settings),
            EndingStage.WatcherSpot(_plant, GRINDER_FRONT, 2, _settings),
        };

        Assert.AreEqual(3, EndingStage.FreeWatcherIndex(_plant, GRINDER_FRONT, 2, _others, _settings));
        Assert.AreEqual(0, EndingStage.FreeWatcherIndex(_plant, GRINDER_FRONT, 0, _others, _settings));
    }

    [Test]
    public void PlantPoint_BesideGrinderOnGround()
    {
        Vector3 _plant = EndingStage.PlantPoint(GRINDER, GRINDER_FRONT, _settings);

        Assert.AreEqual(0f, _plant.y, 1e-4f);
        Vector3 _flat = new(_plant.x, 0f, _plant.z);
        Assert.Greater(_flat.magnitude, 3f);
    }

    [Test]
    public void PlanterStart_WalkDistanceBehindStand()
    {
        Vector3 _plant = EndingStage.PlantPoint(GRINDER, GRINDER_FRONT, _settings);
        Vector3 _stand = EndingStage.PlanterStand(_plant, GRINDER_FRONT, _settings);
        Vector3 _start = EndingStage.PlanterStart(_plant, GRINDER_FRONT, _settings);

        Assert.AreEqual(_settings.WalkDistance, Vector3.Distance(_start, _stand), 1e-3f);
        Assert.AreEqual(_settings.PlanterStandOff, Vector3.Distance(_stand, _plant), 1e-3f);
        // 카메라(앞쪽)에서 멀어지는 쪽에서 걸어온다
        Assert.Less(Vector3.Dot(_start - _plant, GRINDER_FRONT), 0f);
    }

    [Test]
    public void WatcherSpots_RadiusFromPlantAndApart()
    {
        Vector3 _plant = EndingStage.PlantPoint(GRINDER, GRINDER_FRONT, _settings);
        Vector3[] _spots = new Vector3[3];
        for (int i = 0; i < 3; i++)
        {
            _spots[i] = EndingStage.WatcherSpot(_plant, GRINDER_FRONT, i, _settings);
            Assert.AreEqual(_settings.WatcherRadius, Vector3.Distance(_spots[i], _plant), 1e-3f);
        }

        for (int i = 0; i < 3; i++)
        {
            for (int j = i + 1; j < 3; j++)
            {
                Assert.GreaterOrEqual(Vector3.Distance(_spots[i], _spots[j]), 1.6f);
            }
        }
    }

    [Test]
    public void WatcherSpots_AwayFromPlanterPath()
    {
        Vector3 _plant = EndingStage.PlantPoint(GRINDER, GRINDER_FRONT, _settings);
        Vector3 _start = EndingStage.PlanterStart(_plant, GRINDER_FRONT, _settings);
        Vector3 _stand = EndingStage.PlanterStand(_plant, GRINDER_FRONT, _settings);
        for (int i = 0; i < 3; i++)
        {
            Vector3 _spot = EndingStage.WatcherSpot(_plant, GRINDER_FRONT, i, _settings);
            Vector3 _closest = ClosestOnSegment(_start, _stand, _spot);
            Assert.GreaterOrEqual(Vector3.Distance(_spot, _closest), 1f, "지켜보는 사람 " + i);
        }
    }

    [Test]
    public void WatcherSpot_MoreThanSlots_Wraps()
    {
        Vector3 _plant = EndingStage.PlantPoint(GRINDER, GRINDER_FRONT, _settings);

        Assert.DoesNotThrow(() => EndingStage.WatcherSpot(_plant, GRINDER_FRONT, 10, _settings));
    }

    [Test]
    public void CameraStart_InFrontAboveGround()
    {
        Vector3 _plant = EndingStage.PlantPoint(GRINDER, GRINDER_FRONT, _settings);
        Vector3 _camera = EndingStage.CameraStart(_plant, GRINDER_FRONT, _settings);

        Assert.Greater(Vector3.Dot(_camera - _plant, GRINDER_FRONT), 3f);
        Assert.Greater(_camera.y, 1f);
    }

    [Test]
    public void GroundAxe_BesidePlanterStandOnRight()
    {
        Vector3 _plant = EndingStage.PlantPoint(GRINDER, GRINDER_FRONT, _settings);
        Vector3 _stand = EndingStage.PlanterStand(_plant, GRINDER_FRONT, _settings);
        Vector3 _axe = EndingStage.GroundAxeSpot(_plant, GRINDER_FRONT, _settings);
        Vector3 _right = Vector3.Cross(Vector3.up, GRINDER_FRONT.normalized);

        // 무릎 꿇을 때 오른쪽 옆 땅에 도끼를 내려놓은 모습
        Assert.AreEqual(_settings.GroundAxeSide, Vector3.Distance(_axe, _stand), 1e-3f);
        Assert.Greater(Vector3.Dot(_axe - _stand, _right), 0f);
        Assert.AreEqual(0f, _axe.y, 1e-3f);
    }


    [Test]
    public void PlanterStand_HandReachLandsOnPlantPoint()
    {
        var _serialized = new UnityEditor.SerializedObject(_settings);
        _serialized.FindProperty("_planterStandOff").floatValue = 0.5f;
        _serialized.FindProperty("_planterStandSide").floatValue = 0.3f;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        Vector3 _plant = EndingStage.PlantPoint(GRINDER, GRINDER_FRONT, _settings);
        Vector3 _stand = EndingStage.PlanterStand(_plant, GRINDER_FRONT, _settings);
        Vector3 _right = Vector3.Cross(Vector3.up, GRINDER_FRONT.normalized);

        // 서는 곳에서 앞으로 StandOff, 오른쪽으로 StandSide 가면 꿇어 앉은 오른손이 닿는 곳 = 씨앗 자리
        Vector3 _reach = _stand + GRINDER_FRONT.normalized * 0.5f + _right * 0.3f;
        Assert.AreEqual(0f, Vector3.Distance(_reach, _plant), 1e-3f);
    }

    [Test]
    public void PlanterLook_FacesFrontEvenWhenSeedIsToTheSide()
    {
        var _serialized = new UnityEditor.SerializedObject(_settings);
        _serialized.FindProperty("_planterStandSide").floatValue = 0.3f;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        Vector3 _plant = EndingStage.PlantPoint(GRINDER, GRINDER_FRONT, _settings);
        Vector3 _stand = EndingStage.PlanterStand(_plant, GRINDER_FRONT, _settings);

        // 씨앗 쪽으로 몸을 돌리면 손이 닿는 곳이 어긋난다 → 늘 카메라 쪽(정면)을 본다
        Vector3 _look = EndingStage.PlanterLook(_stand, GRINDER_FRONT) - _stand;
        Assert.AreEqual(1f, Vector3.Dot(_look.normalized, GRINDER_FRONT.normalized), 1e-4f);
    }

    [Test]
    public void AxeDownMoment_BeforePlantMoment()
    {
        // 무릎 꿇으며 도끼를 먼저 내려놓고, 빈 오른손으로 씨앗을 심는다.
        Assert.Less(_settings.AxeDownMoment, _settings.PlantMoment);
        Assert.Greater(_settings.AxeDownMoment, 0f);
    }

    [Test]
    public void CameraEnd_AboveCanopyInsideDrawRange()
    {
        Vector3 _plant = EndingStage.PlantPoint(GRINDER, GRINDER_FRONT, _settings);
        Vector3 _end = EndingStage.CameraEnd(_plant, GRINDER_FRONT, _settings);
        Vector3 _look = EndingStage.CameraEndLook(_plant, GRINDER_FRONT, _settings);

        // 숲은 150m까지만 그리고 안개도 90~150m라, 그 안에서 나무 위로 올라 숲을 내려다본다.
        Assert.Greater(_end.y, 20f);
        Assert.Less(_end.y, 60f);
        Assert.Less(Vector3.Distance(new Vector3(_look.x, 0f, _look.z), new Vector3(_end.x, 0f, _end.z)), 150f);
    }

    [Test]
    public void RingEnd_ReachesBeyondWorldTreeAndCorners()
    {
        Bounds _area = new(Vector3.zero, new Vector3(2500f, 1f, 2500f));
        Vector3 _tree = new(0f, 0f, 1400f);

        float _radius = EndingStage.RingEndRadius(_area, _area.center, _tree, 150f);

        Assert.GreaterOrEqual(_radius, 1550f);
        Assert.GreaterOrEqual(_radius, new Vector2(1250f, 1250f).magnitude);
    }

    private static Vector3 ClosestOnSegment(Vector3 _a, Vector3 _b, Vector3 _p)
    {
        Vector3 _ab = _b - _a;
        float _t = Mathf.Clamp01(Vector3.Dot(_p - _a, _ab) / _ab.sqrMagnitude);
        return _a + _ab * _t;
    }
}
