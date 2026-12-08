using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 땅 소품(풀·고사리·돌·그루터기) 배치: seed와 칸 번호만으로 정해지고, 나무 줄기를 피해 밑동 둘레에 놓인다.
public class GroundPropPlacementTests
{
    private const float TRUNK_RADIUS = 0.3f;

    private readonly List<Object> _created = new();
    private Forest _forest;

    [SetUp]
    public void SetUp()
    {
        _forest = TestForests.Create(5, _created, out _);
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

    private static List<Matrix4x4>[] NewLists(int _count)
    {
        var _lists = new List<Matrix4x4>[_count];
        for (int _i = 0; _i < _count; _i++)
        {
            _lists[_i] = new List<Matrix4x4>();
        }

        return _lists;
    }

    private List<Matrix4x4>[] Build(int _chunk, IReadOnlyList<GroundPropKind> _kinds, int _seed = 77)
    {
        List<Matrix4x4>[] _lists = NewLists(_kinds.Count);
        var _locals = new Matrix4x4[_kinds.Count];
        for (int _i = 0; _i < _locals.Length; _i++)
        {
            _locals[_i] = Matrix4x4.identity;
        }

        GroundPropPlacement.Build(_chunk, _forest.Grid, _seed, _forest.PlacementOf, TRUNK_RADIUS, _kinds, _locals, _lists);
        return _lists;
    }

    private int ChunkAt(float _x, float _z)
    {
        // 빈터 한가운데는 나무 자리가 없어 자리 검색으로는 못 찾으니 칸 범위로 찾는다.
        ForestGrid _grid = _forest.Grid;
        int _chunkCount = _grid.ChunksPerSide * _grid.ChunksPerSide;
        for (int _chunk = 0; _chunk < _chunkCount; _chunk++)
        {
            Bounds _bounds = _grid.ChunkBounds(_chunk);
            if (_x >= _bounds.min.x && _x < _bounds.max.x && _z >= _bounds.min.z && _z < _bounds.max.z)
            {
                return _chunk;
            }
        }

        throw new System.ArgumentException("격자 밖");
    }

    [Test]
    public void SameSeed_SameProps()
    {
        var _kinds = new[] { new GroundPropKind(0.5f, false, 0.8f, 1.2f, 5f, 0.2f, 0.8f) };
        int _chunk = ChunkAt(20f, 0f);

        List<Matrix4x4>[] _first = Build(_chunk, _kinds);
        List<Matrix4x4>[] _second = Build(_chunk, _kinds);

        Assert.Greater(_first[0].Count, 0);
        CollectionAssert.AreEqual(_first[0], _second[0]);
    }

    [Test]
    public void Props_StayOutsideTrunks()
    {
        var _kinds = new[] { new GroundPropKind(1f, false, 1f, 1f, 0f, 0.2f, 0.6f) };
        int _chunk = ChunkAt(20f, 0f);

        List<Matrix4x4>[] _lists = Build(_chunk, _kinds);

        var _near = new List<int>();
        foreach (Matrix4x4 _matrix in _lists[0])
        {
            Vector3 _position = _matrix.GetColumn(3);
            _forest.QueryStanding(_position, 3f, _near);
            foreach (int _slot in _near)
            {
                TreePlacement _tree = _forest.PlacementOf(_slot);
                float _distance = Vector2.Distance(new Vector2(_position.x, _position.z), new Vector2(_tree.Position.x, _tree.Position.z));
                Assert.GreaterOrEqual(_distance, TRUNK_RADIUS * _tree.Scale, "소품이 줄기 안에 있다");
            }
        }
    }

    [Test]
    public void ClearingSlots_OnlyClearingKinds()
    {
        // 가운데 비운 곳(분쇄기 자리)에는 InClearing 종류만 놓인다.
        var _kinds = new[]
        {
            new GroundPropKind(0.5f, true, 1f, 1f, 0f, 0.2f, 0.6f),
            new GroundPropKind(0.5f, false, 1f, 1f, 0f, 0.2f, 0.6f),
        };
        int _chunk = ChunkAt(0f, 0f);

        List<Matrix4x4>[] _lists = Build(_chunk, _kinds);

        Assert.Greater(_lists[0].Count, 0, "빈터에 풀이 있어야 한다");
        foreach (Matrix4x4 _matrix in _lists[1])
        {
            Vector3 _position = _matrix.GetColumn(3);
            Assert.Greater(new Vector2(_position.x, _position.z).magnitude, 10f, "빈터 한가운데에 빈터 금지 소품이 있다");
        }
    }

    [Test]
    public void ZeroChance_NoProps()
    {
        var _kinds = new[] { new GroundPropKind(0f, true, 1f, 1f, 0f, 0.2f, 0.6f) };

        List<Matrix4x4>[] _lists = Build(ChunkAt(20f, 0f), _kinds);

        Assert.AreEqual(0, _lists[0].Count);
    }
}
