using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 빛기둥을 세울 유물: 서 있는 유물 자리만. 숲을 다시 맞추면 그 숲 기준으로 다시 센다.
public class RelicBeamPlanTests
{
    private const int HP = 2;
    private readonly List<Object> _created = new();
    private Forest _forest;
    private StageData _stage;

    [SetUp]
    public void SetUp()
    {
        RelicSettings _relics = TestRelics.Make(_created, 1, (20f, 3), (40f, 5), (60f, 7));
        _forest = TestForests.Create(HP, _created, out _stage, 77, 0f, _relics);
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

    [Test]
    public void StandingRelics_ExcludesFelled()
    {
        int _felled = _forest.RelicSlots[1];
        _forest.Hit(_felled, HP, false);

        List<int> _standing = RelicBeamPlan.StandingRelics(_forest);

        CollectionAssert.AreEqual(new[] { _forest.RelicSlots[0], _forest.RelicSlots[2] }, _standing);
    }

    [Test]
    public void StandingRelics_AfterRestore_Recomputed()
    {
        _forest.Hit(_forest.RelicSlots[0], HP, false);
        byte[] _bits = _forest.State.GetFelledBits();

        _forest.Restore(_stage, 77, _bits, null);

        Assert.AreEqual(2, RelicBeamPlan.StandingRelics(_forest).Count);
        CollectionAssert.DoesNotContain(RelicBeamPlan.StandingRelics(_forest), _forest.RelicSlots[0]);
    }
}
