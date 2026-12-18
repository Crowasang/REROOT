using System.Collections.Generic;
using NUnit.Framework;
using R3;
using UnityEngine;

// 찾은 유물 세기: 유물이 쓰러질 때만 한 번 세고 알린다. 저장·스냅샷으로 맞추면 세기만 하고 알리지 않는다.
public class RelicTrackerTests
{
    private const int HP = 2;
    private readonly List<Object> _created = new();
    private readonly List<RelicFound> _events = new();
    private Forest _forest;
    private StageData _stage;
    private RelicTracker _tracker;
    private System.IDisposable _subscription;

    [SetUp]
    public void SetUp()
    {
        RelicSettings _relics = TestRelics.Make(_created, 1, (20f, 3), (40f, 5));
        _forest = TestForests.Create(HP, _created, out _stage, 77, 0f, _relics);
        _tracker = new RelicTracker(_forest);
        _subscription = _tracker.OnFound.Subscribe(_events.Add);
    }

    [TearDown]
    public void TearDown()
    {
        _subscription.Dispose();
        _tracker.Dispose();
        _forest.Dispose();
        foreach (Object _object in _created)
        {
            Object.DestroyImmediate(_object);
        }

        _created.Clear();
        _events.Clear();
    }

    private int NonRelicSlot()
    {
        foreach (int _index in TestForests.StandingNear(_forest))
        {
            if (!_forest.IsRelic(_index))
            {
                return _index;
            }
        }

        Assert.Fail("보통 나무가 없어요");
        return -1;
    }

    [Test]
    public void Total_IsRelicCount()
    {
        Assert.AreEqual(2, _tracker.Total);
        Assert.AreEqual(0, _tracker.Found.CurrentValue);
    }

    [Test]
    public void Felled_Relic_IncrementsFound_AndRaisesOnFound()
    {
        int _relic = _forest.RelicSlots[1];
        _forest.Hit(_relic, HP, false);

        Assert.AreEqual(1, _tracker.Found.CurrentValue);
        Assert.AreEqual(1, _events.Count);
        Assert.AreEqual(_relic, _events[0].Index);
        Assert.AreEqual(5, _events[0].Seeds);
        Assert.AreEqual(_forest.PlacementOf(_relic).Position, _events[0].Position);
    }

    [Test]
    public void Felled_NonRelic_DoesNothing()
    {
        _forest.Hit(NonRelicSlot(), HP, false);

        Assert.AreEqual(0, _tracker.Found.CurrentValue);
        Assert.AreEqual(0, _events.Count);
    }

    [Test]
    public void FirstRelic_IsFirstTrue_SecondFalse()
    {
        _forest.Hit(_forest.RelicSlots[0], HP, false);
        _forest.Hit(_forest.RelicSlots[1], HP, false);

        Assert.IsTrue(_events[0].IsFirst);
        Assert.IsFalse(_events[1].IsFirst);
    }

    [Test]
    public void Restore_WithFelledRelic_CountsButNoEvent()
    {
        _forest.Hit(_forest.RelicSlots[0], HP, false);
        byte[] _bits = _forest.State.GetFelledBits();
        _events.Clear();

        _forest.Restore(_stage, 77, _bits, null);

        Assert.AreEqual(1, _tracker.Found.CurrentValue);
        Assert.AreEqual(0, _events.Count);
    }

    [Test]
    public void Spawn_NewForest_ResetsFound()
    {
        _forest.Hit(_forest.RelicSlots[0], HP, false);

        _forest.Spawn(_stage, 78);

        Assert.AreEqual(0, _tracker.Found.CurrentValue);
    }

    [Test]
    public void AreaHit_FellsRelicAndOthers_OneEventOnly()
    {
        var _near = new List<int>();
        Vector3 _center = _forest.PlacementOf(_forest.RelicSlots[0]).Position;
        _forest.QueryStanding(_center, 6f, _near);
        foreach (int _index in _near)
        {
            _forest.Hit(_index, HP, false);
        }

        // 이미 쓰러진 유물을 또 쳐도 다시 세지 않는다.
        _forest.Hit(_forest.RelicSlots[0], HP, false);

        Assert.Greater(_near.Count, 1);
        Assert.AreEqual(1, _events.Count);
        Assert.AreEqual(1, _tracker.Found.CurrentValue);
    }
}
