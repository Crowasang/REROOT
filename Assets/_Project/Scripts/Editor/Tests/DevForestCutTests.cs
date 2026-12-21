using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 개발용 숲 자르기: 가운데에서 가까운 순서로 정해진 수만큼 쓰러뜨리고, 새로 쓰러진 유물의 씨앗만 더한다.
public class DevForestCutTests
{
    private const int HP = 2;
    private readonly List<Object> _created = new();
    private Forest _forest;

    [SetUp]
    public void SetUp()
    {
        RelicSettings _relics = TestRelics.Make(_created, 5, (20f, 3), (40f, 5));
        _forest = TestForests.Create(HP, _created, out _, 77, 0f, _relics);
    }

    [TearDown]
    public void TearDown()
    {
        _forest.Dispose();
        foreach (Object _object in _created)
        {
            Object.DestroyImmediate(_object);
        }

        _created.Clear();
    }

    private static bool IsSet(byte[] _bits, int _slot) => (_bits[_slot >> 3] & (1 << (_slot & 7))) != 0;

    [Test]
    public void Cut_FellsNearestFirst()
    {
        DevForestCut.Result _result = DevForestCut.Cut(_forest, 10);

        float _farthestFelled = 0f;
        float _nearestStanding = float.MaxValue;
        int _felled = 0;
        for (int i = 0; i < _forest.Grid.SlotCount; i++)
        {
            if (!_forest.Grid.Exists(i))
            {
                continue;
            }

            float _distance = _forest.Grid.CellCenter(i).magnitude;
            if (IsSet(_result.FelledBits, i))
            {
                _felled++;
                _farthestFelled = Mathf.Max(_farthestFelled, _distance);
            }
            else
            {
                _nearestStanding = Mathf.Min(_nearestStanding, _distance);
            }
        }

        Assert.AreEqual(10, _felled);
        Assert.LessOrEqual(_farthestFelled, _nearestStanding);
    }

    [Test]
    public void Cut_All_AddsEveryRelicSeed()
    {
        DevForestCut.Result _result = DevForestCut.Cut(_forest, _forest.TreeCount);

        Assert.AreEqual(8, _result.AddedSeeds);
    }

    [Test]
    public void Cut_RelicAlreadyFelled_NotCountedAgain()
    {
        int _relic = _forest.RelicSlots[0];
        _forest.Hit(_relic, 1000, false);

        DevForestCut.Result _result = DevForestCut.Cut(_forest, _forest.TreeCount);

        Assert.AreEqual(5, _result.AddedSeeds);
    }
}
