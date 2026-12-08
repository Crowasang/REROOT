using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 칸별 인스턴싱 목록: 서 있고 근처 오브젝트가 아닌 나무만 담고, 쓰러지면 다시 만들고, 멀어지면 버린다.
public class ChunkInstanceCacheTests
{
    private static readonly Matrix4x4[] IDENTITY_LOCALS = { Matrix4x4.identity };
    private readonly List<Object> _created = new();
    private Forest _forest;
    private ChunkInstanceCache _cache;
    private int _chunk;
    private List<int> _slots;

    [SetUp]
    public void SetUp()
    {
        _forest = TestForests.Create(1, _created, out _);
        _cache = new ChunkInstanceCache(1);

        int _first = TestForests.StandingNear(_forest)[0];
        _chunk = _forest.Grid.ChunkOf(_first);
        _slots = new List<int>();
        int _start = _forest.Grid.FirstSlotOfChunk(_chunk);
        for (int _slot = _start; _slot < _start + _forest.Grid.SlotsPerChunk; _slot++)
        {
            if (_forest.Grid.Exists(_slot))
            {
                _slots.Add(_slot);
            }
        }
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

    private void Build(HashSet<int> _near)
    {
        _cache.Build(_chunk, _forest.Grid, _forest.State, _forest.PlacementOf, _ => 0, _near.Contains, IDENTITY_LOCALS);
    }

    private int CountInChunk()
    {
        Assert.IsTrue(_cache.TryGet(_chunk, out IReadOnlyList<List<Matrix4x4>> _perKind));
        return _perKind[0].Count;
    }

    [Test]
    public void Build_SkipsFelledAndNear()
    {
        Assert.GreaterOrEqual(_slots.Count, 3);
        _forest.Hit(_slots[0], 1, false);
        var _near = new HashSet<int> { _slots[1] };

        Build(_near);

        Assert.AreEqual(_slots.Count - 2, CountInChunk());
        Assert.IsFalse(_cache.NeedsBuild(_chunk));

        // 담긴 행렬은 나무 배치(위치)를 따른다.
        TreePlacement _placement = _forest.PlacementOf(_slots[2]);
        Assert.IsTrue(_cache.TryGet(_chunk, out IReadOnlyList<List<Matrix4x4>> _perKind));
        Assert.IsTrue(_perKind[0].Exists(_matrix => (_matrix.GetPosition() - _placement.Position).sqrMagnitude < 1e-6f));
    }

    [Test]
    public void MarkDirty_RebuildReflectsNewFelled()
    {
        var _near = new HashSet<int>();
        Build(_near);
        int _before = CountInChunk();

        _forest.Hit(_slots[0], 1, false);
        _cache.MarkDirty(_chunk);
        Assert.IsTrue(_cache.NeedsBuild(_chunk));
        Build(_near);

        Assert.AreEqual(_before - 1, CountInChunk());
    }

    [Test]
    public void Release_FreesChunk()
    {
        Build(new HashSet<int>());

        _cache.Release(_chunk);

        Assert.IsFalse(_cache.TryGet(_chunk, out _));
        Assert.IsTrue(_cache.NeedsBuild(_chunk));
        Assert.AreEqual(0, _cache.Count);
    }

    private bool Prepare(ref int _budget)
    {
        return _cache.TryPrepare(_chunk, ref _budget, _forest.Grid, _forest.State, _forest.PlacementOf, _ => 0, _ => false, IDENTITY_LOCALS);
    }

    [Test]
    public void Prepare_NoBudget_DirtyChunk_KeepsDrawingStaleList()
    {
        Build(new HashSet<int>());
        int _before = CountInChunk();
        _forest.Hit(_slots[0], 1, false);
        _cache.MarkDirty(_chunk);

        int _budget = 0;
        Assert.IsTrue(Prepare(ref _budget));

        // 예산이 없으면 칸을 비우지 않고 지난 목록을 한 프레임 더 그린다.
        Assert.AreEqual(_before, CountInChunk());
        Assert.IsTrue(_cache.NeedsBuild(_chunk));
        Assert.AreEqual(0, _budget);
    }

    [Test]
    public void Prepare_NoBudget_NewChunk_NothingToDraw()
    {
        int _budget = 0;
        Assert.IsFalse(Prepare(ref _budget));
    }

    [Test]
    public void Prepare_WithBudget_BuildsAndSpends()
    {
        _forest.Hit(_slots[0], 1, false);
        int _budget = 1;

        Assert.IsTrue(Prepare(ref _budget));

        Assert.AreEqual(0, _budget);
        Assert.AreEqual(_slots.Count - 1, CountInChunk());
        Assert.IsFalse(_cache.NeedsBuild(_chunk));
    }
}
