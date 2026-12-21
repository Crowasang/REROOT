using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 통나무 빨려 들어오기 계산: 최근 쓰러진 자리 중 가방이 는 양이 덮는 만큼만(남·일꾼이 벤 나무 제외), 가까운 순서로 최대 6개,
// 더 많으면 크기를 키우고, 한 번 쓴 자리는 다시 안 쓴다.
public class LogPullPlannerTests
{
    private readonly List<Vector3> _results = new();

    private static LogPullPlanner NewPlanner(int _maxRecorded = 64)
    {
        return new LogPullPlanner(6, _maxRecorded, 0.4f, 0.03f, 1.6f);
    }

    [Test]
    public void NoRecords_TakesNothing()
    {
        LogPullPlanner _planner = NewPlanner();

        Assert.AreEqual(0, _planner.Take(Vector3.zero, 1f, 1000, _results, out float _scale));
        Assert.AreEqual(1f, _scale);
    }

    [Test]
    public void Recent_TakenNearestFirst()
    {
        LogPullPlanner _planner = NewPlanner();
        _planner.RecordFelled(new Vector3(0f, 0f, 10f), 1f, 1);
        _planner.RecordFelled(new Vector3(0f, 0f, 3f), 1f, 1);
        _planner.RecordFelled(new Vector3(0f, 0f, 6f), 1f, 1);

        Assert.AreEqual(3, _planner.Take(Vector3.zero, 1.1f, 1000, _results, out _));
        CollectionAssert.AreEqual(new[] { 3f, 6f, 10f }, new[] { _results[0].z, _results[1].z, _results[2].z });
    }

    [Test]
    public void Old_Ignored()
    {
        LogPullPlanner _planner = NewPlanner();
        _planner.RecordFelled(Vector3.one, 0f, 1);

        Assert.AreEqual(0, _planner.Take(Vector3.zero, 1f, 1000, _results, out _));
    }

    [Test]
    public void MoreThanMax_SixAndBigger()
    {
        LogPullPlanner _planner = NewPlanner();
        for (int i = 0; i < 10; i++)
        {
            _planner.RecordFelled(new Vector3(i, 0f, 0f), 1f, 1);
        }

        Assert.AreEqual(6, _planner.Take(Vector3.zero, 1f, 1000, _results, out float _scale));
        Assert.AreEqual(1.12f, _scale, 0.0001f);
    }

    [Test]
    public void Scale_Capped()
    {
        LogPullPlanner _planner = NewPlanner(200);
        for (int i = 0; i < 100; i++)
        {
            _planner.RecordFelled(new Vector3(i, 0f, 0f), 1f, 1);
        }

        _planner.Take(Vector3.zero, 1f, 1000, _results, out float _scale);
        Assert.AreEqual(1.6f, _scale, 0.0001f);
    }

    [Test]
    public void Taken_NotReused()
    {
        LogPullPlanner _planner = NewPlanner();
        _planner.RecordFelled(Vector3.one, 1f, 1);
        _planner.Take(Vector3.zero, 1f, 1000, _results, out _);

        Assert.AreEqual(0, _planner.Take(Vector3.zero, 1f, 1000, _results, out _));
    }

    [Test]
    public void Overflow_DropsOldest()
    {
        LogPullPlanner _planner = NewPlanner(3);
        _planner.RecordFelled(new Vector3(1f, 0f, 0f), 1f, 1);
        for (int i = 0; i < 3; i++)
        {
            _planner.RecordFelled(new Vector3(5f + i, 0f, 0f), 1f, 1);
        }

        _planner.Take(Vector3.zero, 1f, 1000, _results, out _);
        Assert.IsFalse(_results.Contains(new Vector3(1f, 0f, 0f)));
    }

    [Test]
    public void RecordedAfterGain_StillTaken()
    {
        LogPullPlanner _planner = NewPlanner();
        _planner.RecordFelled(Vector3.one, 1.05f, 1);

        Assert.AreEqual(1, _planner.Take(Vector3.zero, 1.1f, 1000, _results, out _));
    }

    [Test]
    public void Gain_LimitsToTreesItCovers()
    {
        LogPullPlanner _planner = NewPlanner();
        _planner.RecordFelled(new Vector3(0f, 0f, 1f), 1f, 10);
        _planner.RecordFelled(new Vector3(0f, 0f, 2f), 1f, 10);
        _planner.RecordFelled(new Vector3(0f, 0f, 3f), 1f, 10);

        Assert.AreEqual(2, _planner.Take(Vector3.zero, 1f, 20, _results, out _));
        CollectionAssert.AreEqual(new[] { 1f, 2f }, new[] { _results[0].z, _results[1].z });
    }

    [Test]
    public void Gain_SmallerThanTree_StillTakesNearest()
    {
        LogPullPlanner _planner = NewPlanner();
        _planner.RecordFelled(Vector3.one, 1f, 50);

        Assert.AreEqual(1, _planner.Take(Vector3.zero, 1f, 10, _results, out _));
    }

    [Test]
    public void Scale_CountsOnlyCoveredTrees()
    {
        LogPullPlanner _planner = NewPlanner();
        for (int i = 0; i < 10; i++)
        {
            _planner.RecordFelled(new Vector3(i, 0f, 0f), 1f, 10);
        }

        Assert.AreEqual(6, _planner.Take(Vector3.zero, 1f, 80, _results, out float _scale));
        Assert.AreEqual(1.06f, _scale, 0.0001f);
    }
}
