using System.Collections.Generic;

// 서버 일꾼 명단과 나무 예약(순수). 일꾼(CrewWorker)이 스폰될 때 Add, 디스폰될 때 Remove.
public sealed class CrewRoster : ICrewRoster
{
    private readonly List<ICrewMember> _members = new();
    private readonly HashSet<int> _reserved = new();

    public IReadOnlyList<ICrewMember> Members => _members;
    public ICollection<int> Reserved => _reserved;

    public bool TryGet(ulong _attackerId, out ICrewMember _member)
    {
        _member = null;
        if (!CrewIds.TryGetSlot(_attackerId, out int _slot))
        {
            return false;
        }

        foreach (ICrewMember _candidate in _members)
        {
            if (_candidate.Slot == _slot)
            {
                _member = _candidate;
                return true;
            }
        }

        return false;
    }

    public void Add(ICrewMember _member)
    {
        if (_member != null && !_members.Contains(_member))
        {
            _members.Add(_member);
        }
    }

    public void Remove(ICrewMember _member)
    {
        _members.Remove(_member);
    }

    public bool TryReserve(int _treeIndex)
    {
        return _reserved.Add(_treeIndex);
    }

    public void Release(int _treeIndex)
    {
        _reserved.Remove(_treeIndex);
    }

    public void ServerClearAll()
    {
        foreach (ICrewMember _member in _members)
        {
            _member.ServerTake(int.MaxValue);
        }

        _reserved.Clear();
    }
}
