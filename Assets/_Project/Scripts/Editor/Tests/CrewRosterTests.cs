using NUnit.Framework;
using UnityEngine;

// 서버 일꾼 명단: 타격 id로 찾기, 나무 예약, 판 초기화.
public class CrewRosterTests
{
    private sealed class FakeMember : ICrewMember
    {
        public FakeMember(int _slot, int _wood) { Slot = _slot; WoodCount = _wood; }
        public int Slot { get; }
        public Vector3 Position => Vector3.zero;
        public int WoodCount { get; private set; }
        public int ServerAddAll(int _amount) { WoodCount += _amount; return _amount; }
        public int ServerTake(int _amount) { int _taken = Mathf.Min(_amount, WoodCount); WoodCount -= _taken; return _taken; }
    }

    [Test]
    public void TryGet_FindsBySlotAttackerId()
    {
        var _roster = new CrewRoster();
        var _member = new FakeMember(2, 0);
        _roster.Add(_member);
        Assert.IsTrue(_roster.TryGet(CrewIds.ToAttackerId(2), out ICrewMember _found));
        Assert.AreSame(_member, _found);
    }

    [Test]
    public void TryGet_PlayerId_False()
    {
        var _roster = new CrewRoster();
        _roster.Add(new FakeMember(0, 0));
        Assert.IsFalse(_roster.TryGet(0, out _));
    }

    [Test]
    public void TryGet_RemovedMember_False()
    {
        var _roster = new CrewRoster();
        var _member = new FakeMember(1, 0);
        _roster.Add(_member);
        _roster.Remove(_member);
        Assert.IsFalse(_roster.TryGet(CrewIds.ToAttackerId(1), out _));
    }

    [Test]
    public void Reserve_Twice_SecondFails()
    {
        var _roster = new CrewRoster();
        Assert.IsTrue(_roster.TryReserve(42));
        Assert.IsFalse(_roster.TryReserve(42));
        Assert.IsTrue(_roster.Reserved.Contains(42));
    }

    [Test]
    public void Release_AllowsReserveAgain()
    {
        var _roster = new CrewRoster();
        _roster.TryReserve(42);
        _roster.Release(42);
        Assert.IsTrue(_roster.TryReserve(42));
    }

    [Test]
    public void ClearAll_EmptiesBackpacksAndReservations()
    {
        var _roster = new CrewRoster();
        var _member = new FakeMember(0, 30);
        _roster.Add(_member);
        _roster.TryReserve(7);
        _roster.ServerClearAll();
        Assert.AreEqual(0, _member.WoodCount);
        Assert.AreEqual(0, _roster.Reserved.Count);
    }
}
