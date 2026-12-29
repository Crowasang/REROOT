using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 근처 나무 집합: 보는 위치에서 반지름 안의 서 있는 나무만 오브젝트로 꺼낸다.
public class TreeSpawnerNearSetTests
{
    private readonly List<Object> _created = new();

    [TearDown]
    public void TearDown()
    {
        foreach (Object _object in _created)
        {
            Object.DestroyImmediate(_object);
        }

        _created.Clear();
    }

    [Test]
    public void Compute_OnlyStandingInRadius()
    {
        Forest _forest = TestForests.Create(1, _created, out _);
        var _near = new HashSet<int>();
        Vector3 _viewer = new(25f, 1.7f, 0f);

        NearSet.Compute(_forest.Grid, _forest.State, _viewer, 10f, _near);

        Assert.IsNotEmpty(_near);
        float _limit = 10f + _forest.Grid.Spacing * 0.5f;
        foreach (int _slot in _near)
        {
            Assert.IsTrue(_forest.Grid.Exists(_slot));
            Assert.LessOrEqual(Vector2.Distance(_forest.Grid.CellCenter(_slot), new Vector2(_viewer.x, _viewer.z)), _limit);
        }
    }

    [Test]
    public void Compute_ExcludesFelled()
    {
        Forest _forest = TestForests.Create(1, _created, out _);
        var _near = new HashSet<int>();
        Vector3 _viewer = new(25f, 0f, 0f);
        NearSet.Compute(_forest.Grid, _forest.State, _viewer, 10f, _near);
        int _victim = new List<int>(_near)[0];

        _forest.Hit(_victim, 1, false);
        NearSet.Compute(_forest.Grid, _forest.State, _viewer, 10f, _near);

        CollectionAssert.DoesNotContain(_near, _victim);
    }
}
