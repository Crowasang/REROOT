using System.Collections.Generic;
using NUnit.Framework;
using R3;
using UnityEngine;

// 숲 본체: 번호로 나무를 치고, 쓰러짐을 한 번씩만 알리고, 저장된 상태를 연출 없이 되살린다.
public class ForestTests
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
    public void Forest_QueryStanding_ExcludesFelled()
    {
        Forest _forest = TestForests.Create(1, _created, out _);
        List<int> _near = TestForests.StandingNear(_forest);
        Assert.IsNotEmpty(_near);
        int _target = _near[0];

        _forest.Hit(_target, 1, false);

        CollectionAssert.DoesNotContain(TestForests.StandingNear(_forest), _target);
        Assert.IsFalse(_forest.IsStanding(_target));
        Assert.AreEqual(TestForests.TREE_COUNT, _forest.TreeCount);
    }

    [Test]
    public void Hit_ManyFelled_EachReportedOnce()
    {
        Forest _forest = TestForests.Create(1, _created, out _);
        List<int> _near = TestForests.StandingNear(_forest);
        Assert.GreaterOrEqual(_near.Count, 5);

        int _felled = 0;
        int _hits = 0;
        using var _felledSubscription = _forest.OnTreeFelled.Subscribe(_ => _felled++);
        using var _hitSubscription = _forest.OnTreeHit.Subscribe(_ => _hits++);

        for (int _round = 0; _round < 2; _round++)
        {
            for (int _i = 0; _i < 5; _i++)
            {
                _forest.Hit(_near[_i], 1, false);
            }
        }

        Assert.AreEqual(5, _felled);
        Assert.AreEqual(5, _hits);
        Assert.AreEqual(5, _forest.FelledCount);
    }

    [Test]
    public void Hit_ReportsPlacementAndDamage()
    {
        Forest _forest = TestForests.Create(10, _created, out _);
        int _target = TestForests.StandingNear(_forest)[0];

        ForestHit _hit = _forest.Hit(_target, 4, true);

        Assert.AreEqual(_target, _hit.Index);
        Assert.AreEqual(4, _hit.Damage);
        Assert.IsTrue(_hit.IsCritical);
        Assert.IsFalse(_hit.IsFelled);
        Assert.AreEqual(_forest.PlacementOf(_target).Position, _hit.Position);
        Assert.AreEqual(6, _forest.State.GetHp(_target, 10));
    }

    [Test]
    public void QueryHittable_UsesTrunkPosition()
    {
        Forest _forest = TestForests.Create(10, _created, out _);
        int _target = TestForests.StandingNear(_forest)[0];
        Vector3 _trunk = _forest.PlacementOf(_target).Position;
        var _results = new List<int>();

        // 줄기 바로 옆은 맞고, 줄기에서 (반지름 + 줄기 굵기 + 여유)만큼 떨어진 곳은 안 맞는다.
        _forest.QueryHittable(_trunk + new Vector3(0.1f, 1.5f, 0f), 0.35f, _results);
        CollectionAssert.Contains(_results, _target);

        float _far = 0.35f + _forest.TrunkRadiusOf(_target) + 0.2f;
        _forest.QueryHittable(_trunk + new Vector3(_far, 0f, 0f), 0.35f, _results);
        CollectionAssert.DoesNotContain(_results, _target);
    }

    [Test]
    public void Restore_SetsStateWithoutEvents()
    {
        Forest _source = TestForests.Create(10, _created, out StageData _stage);
        List<int> _near = TestForests.StandingNear(_source);
        _source.Hit(_near[0], 10, false);
        _source.Hit(_near[1], 3, false);

        Forest _target = TestForests.Create(10, _created, out _);
        int _hits = 0;
        int _felled = 0;
        int _spawned = 0;
        using var _a = _target.OnTreeHit.Subscribe(_ => _hits++);
        using var _b = _target.OnTreeFelled.Subscribe(_ => _felled++);
        using var _c = _target.OnSpawned.Subscribe(_ => _spawned++);

        _target.Restore(_stage, 77, _source.State.GetFelledBits(), _source.State.Damaged);

        Assert.AreEqual(0, _hits);
        Assert.AreEqual(0, _felled);
        Assert.AreEqual(1, _spawned);
        Assert.AreEqual(77, _target.Seed);
        Assert.IsFalse(_target.IsStanding(_near[0]));
        Assert.AreEqual(7, _target.State.GetHp(_near[1], 10));
        Assert.AreEqual(1, _target.FelledCount);
    }

    // 옛 세이브에는 지금 최대 체력보다 큰 값이 남아 있을 수 있다.
    [Test]
    public void Restore_DamagedHpAboveMax_IsClampedToMax()
    {
        Forest _forest = TestForests.Create(10, _created, out StageData _stage);
        int _tree = TestForests.StandingNear(_forest)[0];

        _forest.Restore(_stage, 77, _forest.State.GetFelledBits(), new Dictionary<int, int> { [_tree] = 500 });

        Assert.IsTrue(_forest.Hit(_tree, 10, false).IsFelled);
        _forest.Dispose();
    }

    // 나무는 거리와 상관없이 체력과 보상이 같다.
    [Test]
    public void FartherTree_HasSameHpAndReward()
    {
        Forest _forest = TestForests.Create(10, _created, out _);
        TreePlacement _near = _forest.PlacementOf(TestForests.StandingNear(_forest, 20f)[0]);
        TreePlacement _far = _forest.PlacementOf(TestForests.StandingNear(_forest, 50f)[0]);

        Assert.AreEqual(10, _forest.MaxHpFor(_near));
        Assert.AreEqual(10, _forest.MaxHpFor(_far));
        Assert.AreEqual(_forest.RewardFor(_near), _forest.RewardFor(_far));
        _forest.Dispose();
    }

    // 배치를 기억해 두고 쓰므로, 숲이 바뀌면 옛 배치가 남지 않아야 한다.
    [Test]
    public void PlacementOf_새_숲을_깔면_옛_배치를_잊는다()
    {
        Forest _forest = TestForests.Create(1, _created, out _);
        int _index = TestForests.StandingNear(_forest)[0];
        Vector3 _old = _forest.PlacementOf(_index).Position;
        Assert.AreEqual(_old, _forest.PlacementOf(_index).Position);

        _forest.Spawn(_forest.Stage, 999);

        Assert.AreNotEqual(_old, _forest.PlacementOf(_index).Position);
    }
}
