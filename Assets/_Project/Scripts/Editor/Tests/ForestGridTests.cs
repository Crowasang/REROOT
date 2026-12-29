using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 100만 그루 숲 격자: 나무 수는 정확히 목표만큼, 가운데는 비우고, 번호는 칸(청크) 단위로 묶인다.
public class ForestGridTests
{
    private static readonly ForestGrid BIG = new(1_000_000, 2.5f, 20, 14f, Vector2.zero);

    [Test]
    public void TreeCount_EqualsGoal()
    {
        Assert.AreEqual(1_000_000, BIG.TreeCount);

        int _count = 0;
        for (int _slot = 0; _slot < BIG.SlotCount; _slot++)
        {
            if (BIG.Exists(_slot))
            {
                _count++;
            }
        }

        Assert.AreEqual(1_000_000, _count);
    }

    [Test]
    public void CenterIsCleared()
    {
        var _slots = new List<int>();
        var _grid = new ForestGrid(1_000, 2.5f, 20, 14f, Vector2.zero);

        // 비움 반지름보다 넉넉히 넓게 훑어서, 14m 안쪽 자리는 하나도 없어야 한다.
        for (int _slot = 0; _slot < _grid.SlotCount; _slot++)
        {
            if (_grid.Exists(_slot) && _grid.CellCenter(_slot).magnitude < 14f)
            {
                _slots.Add(_slot);
            }
        }

        CollectionAssert.IsEmpty(_slots);
        Assert.AreEqual(1_000, _grid.TreeCount);
    }

    [Test]
    public void ChunkOf_FirstSlotOfChunk_RoundTrip()
    {
        int[] _samples = { 0, 1, 399, 400, 12_345, 777_777, BIG.SlotCount - 1 };
        foreach (int _slot in _samples)
        {
            int _first = BIG.FirstSlotOfChunk(BIG.ChunkOf(_slot));
            Assert.LessOrEqual(_first, _slot);
            Assert.Less(_slot, _first + BIG.SlotsPerChunk);

            // 자리의 칸 중심은 그 칸(청크)의 경계 안에 있다.
            Vector2 _center = BIG.CellCenter(_slot);
            Bounds _bounds = BIG.ChunkBounds(BIG.ChunkOf(_slot));
            Assert.IsTrue(_center.x >= _bounds.min.x && _center.x <= _bounds.max.x
                && _center.y >= _bounds.min.z && _center.y <= _bounds.max.z, $"slot {_slot}");
        }
    }

    [Test]
    public void QuerySlots_ReturnsOnlyCellsInRadius()
    {
        var _grid = new ForestGrid(100, 2.5f, 20, 0f, Vector2.zero);
        var _results = new List<int>();
        Vector3 _center = new(3f, 0f, -2f);
        const float RADIUS = 6f;
        float _limit = RADIUS + _grid.Spacing * 0.5f;

        _grid.QuerySlots(_center, RADIUS, _results);

        var _expected = new HashSet<int>();
        for (int _slot = 0; _slot < _grid.SlotCount; _slot++)
        {
            if (_grid.Exists(_slot) && Vector2.Distance(_grid.CellCenter(_slot), new Vector2(_center.x, _center.z)) <= _limit)
            {
                _expected.Add(_slot);
            }
        }

        Assert.IsNotEmpty(_expected);
        CollectionAssert.AreEquivalent(_expected, _results);
    }

    [Test]
    public void QuerySlots_OutsideGrid_ReturnsOnlyInside()
    {
        var _grid = new ForestGrid(100, 2.5f, 20, 0f, Vector2.zero);
        var _results = new List<int> { 42 };

        _grid.QuerySlots(new Vector3(10_000f, 0f, 10_000f), 5f, _results);
        CollectionAssert.IsEmpty(_results);

        // 격자 가장자리(한 변 10칸 = 약 12.5m)에 걸친 구: 안쪽 자리만 돌려준다.
        Assert.DoesNotThrow(() => _grid.QuerySlots(new Vector3(14f, 0f, 0f), 4f, _results));
        Assert.IsNotEmpty(_results);
        foreach (int _slot in _results)
        {
            Assert.IsTrue(_grid.Exists(_slot));
        }
    }

    [Test]
    public void SlotsInReach_칸을_세운_수의_평균과_맞는다([Values(70f, 175f)] float _radius)
    {
        // 칸(50m) 안 여러 자리에 서서, 칸까지의 거리가 반지름 안인 칸을 센다.
        int _chunks = 0;
        const int STEPS = 10;
        for (int i = 0; i < STEPS * STEPS; i++)
        {
            var _viewer = new Vector3(300f + (i % STEPS + 0.5f) * 5f, 0f, 200f + (i / STEPS + 0.5f) * 5f);
            for (int _chunk = 0; _chunk < BIG.ChunksPerSide * BIG.ChunksPerSide; _chunk++)
            {
                if (BIG.ChunkBounds(_chunk).SqrDistance(_viewer) <= _radius * _radius)
                {
                    _chunks++;
                }
            }
        }

        float _average = (float)_chunks / (STEPS * STEPS) * BIG.SlotsPerChunk;
        Assert.AreEqual(_average, BIG.SlotsInReach(_radius), _average * 0.03f);
    }
}
