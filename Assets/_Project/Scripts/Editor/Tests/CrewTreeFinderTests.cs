using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 일꾼 나무 찾기: 가운데가 많이 비어도 가장 가까운 나무를 고르고, 맡은 나무·유물·너무 먼 나무는 고르지 않는다.
public class CrewTreeFinderTests
{
    // 50m 칸이 여러 개 통째로 비는 크기(한 변 약 350m)
    private const int BIG_FOREST = 20_000;

    private readonly List<Object> _created = new();
    private Forest _forest;
    private CrewSettings _crew;
    private CrewRoster _roster;
    private CrewTreeFinder _finder;

    [SetUp]
    public void SetUp()
    {
        Build(TestForests.TREE_COUNT);
    }

    private void Build(int _treeCount)
    {
        _finder?.Dispose();
        _forest?.Dispose();
        _forest = TestForests.Create(1, _created, out _, _treeCount: _treeCount);
        _crew = ScriptableObject.CreateInstance<CrewSettings>();
        _created.Add(_crew);
        _roster = new CrewRoster();
        _finder = new CrewTreeFinder(_forest, _roster, _crew);
    }

    [TearDown]
    public void TearDown()
    {
        _finder.Dispose();
        _forest.Dispose();
        foreach (Object _object in _created)
        {
            Object.DestroyImmediate(_object);
        }

        _created.Clear();
    }

    private void FellWithin(float _radius)
    {
        var _slots = new List<int>();
        _forest.Grid.QuerySlots(Vector3.zero, _radius, _slots);
        foreach (int _slot in _slots)
        {
            _forest.State.ApplyDamage(_slot, 100, 1);
        }
    }

    // 모든 나무를 하나씩 봐서 찾은 답
    private int NearestByFullScan(Vector3 _from)
    {
        int _best = -1;
        float _bestDistance = float.MaxValue;
        for (int i = 0; i < _forest.Grid.SlotCount; i++)
        {
            if (!_forest.IsStanding(i) || _roster.Reserved.Contains(i))
            {
                continue;
            }

            Vector3 _offset = _forest.PlacementOf(i).Position - _from;
            float _distance = _offset.x * _offset.x + _offset.z * _offset.z;
            if (_distance < _bestDistance)
            {
                _bestDistance = _distance;
                _best = i;
            }
        }

        return _best;
    }

    [Test]
    public void PicksNearest_WhereverStanding([Values(0f, 25f, 45f)] float _cleared)
    {
        FellWithin(_cleared);
        foreach (Vector3 _from in new[] { new Vector3(3f, 0f, 3f), new Vector3(30f, 5f, -12f), new Vector3(-50f, 0f, 48f), new Vector3(300f, 0f, 0f) })
        {
            int _expected = NearestByFullScan(_from);
            Assert.IsTrue(_finder.TryAssign(_from, out int _picked));
            Assert.AreEqual(_expected, _picked, $"{_from}");
        }
    }

    [Test]
    public void SkipsReserved_AndReservesPicked()
    {
        Assert.IsTrue(_finder.TryAssign(Vector3.zero, out int _first));
        Assert.IsTrue(_finder.TryAssign(Vector3.zero, out int _second));

        Assert.AreNotEqual(_first, _second);
        Assert.IsTrue(_roster.Reserved.Contains(_first));
        Assert.IsTrue(_roster.Reserved.Contains(_second));
    }

    [Test]
    public void NewForest_ForgetsEmptyChunks()
    {
        // 작은 숲은 칸마다 원래 나무 없는 자리가 있어 통째로 비는 칸이 없다.
        Build(BIG_FOREST);
        Vector3 _from = new(100f, 0f, 100f);
        FellWithin(10_000f);
        Assert.IsFalse(_finder.TryAssign(_from, out _));

        _forest.Spawn(_forest.Stage, _forest.Seed);
        int _expected = NearestByFullScan(_from);

        Assert.IsTrue(_finder.TryAssign(_from, out int _picked));
        Assert.AreEqual(_expected, _picked);
    }

    [Test]
    public void RemembersEmptyChunks_ButSeesLaterFells()
    {
        // 넓혀 가며 여러 번 찾아도(비었다고 기억한 칸이 늘어도) 늘 가장 가까운 나무다.
        Build(BIG_FOREST);
        Vector3 _from = new(3f, 0f, 3f);
        foreach (float _cleared in new[] { 40f, 80f, 120f, 160f })
        {
            FellWithin(_cleared);
            int _expected = NearestByFullScan(_from);
            Assert.IsTrue(_finder.TryAssign(_from, out int _picked));
            Assert.AreEqual(_expected, _picked, $"{_cleared}");
        }
    }

    [Test]
    public void EmptyForest_ReturnsFalse()
    {
        FellWithin(10_000f);

        Assert.IsFalse(_finder.TryAssign(Vector3.zero, out int _picked));
        Assert.AreEqual(-1, _picked);
    }

    [Test]
    public void BeyondMaxRadius_ReturnsFalse()
    {
        Assert.IsFalse(_finder.TryAssign(new Vector3(_crew.MaxSearchRadius + 500f, 0f, 0f), out _));
    }

    // 숲은 정사각형이라 귀퉁이가 가장 멀다. 한 귀퉁이를 다 벤 일꾼이 맞은편 귀퉁이까지 찾을 수 있어야 끝까지 일한다.
    [Test]
    public void RealSettings_SearchReachesFromCornerToCorner()
    {
        CoopSettings _coop = AssetDatabase.LoadAssetAtPath<CoopSettings>("Assets/_Project/Data/Coop/CoopSettings_01_Default.asset");
        CrewSettings _real = AssetDatabase.LoadAssetAtPath<CrewSettings>("Assets/_Project/Data/Coop/CrewSettings_01_Default.asset");
        ForestGrid _grid = new(_coop.ForestTreeCount, _coop.TreeSpacing, _coop.TreeChunkCells, _coop.TreeClearRadius, Vector2.zero);

        Assert.GreaterOrEqual(_real.MaxSearchRadius, _grid.Area.size.magnitude);
    }
}
