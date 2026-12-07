using System.Collections.Generic;

// 바닥에 놓인 목재 조각의 순서 장부(순수). 한도를 넘으면 가장 오래된 조각의 id를 돌려줘 치우게 한다.
public sealed class FloorWoodLedger
{
    private readonly int _limit;
    private readonly LinkedList<ulong> _order = new();
    private readonly Dictionary<ulong, LinkedListNode<ulong>> _nodes = new();

    public FloorWoodLedger(int _limit)
    {
        this._limit = _limit;
    }

    public int Count => _nodes.Count;

    /// <summary>조각을 장부에 올린다. 한도를 넘으면 가장 오래된 조각의 id를 장부에서 지우고 돌려준다(호출한 쪽이 치운다).</summary>
    public ulong? Add(ulong _networkObjectId)
    {
        if (_nodes.ContainsKey(_networkObjectId))
        {
            return null;
        }

        _nodes[_networkObjectId] = _order.AddLast(_networkObjectId);
        if (_nodes.Count <= _limit)
        {
            return null;
        }

        ulong _oldest = _order.First.Value;
        Remove(_oldest);
        return _oldest;
    }

    /// <summary>줍거나 치워서 사라진 조각을 장부에서 지운다. 모르는 id는 무시한다.</summary>
    public void Remove(ulong _networkObjectId)
    {
        if (_nodes.Remove(_networkObjectId, out LinkedListNode<ulong> _node))
        {
            _order.Remove(_node);
        }
    }

    /// <summary>장부의 모든 id를 오래된 순서로 _into에 옮겨 담고(앞 내용은 지운다) 장부를 비운다(REROOT 때 바닥 조각 모두 치우기).</summary>
    public void TakeAll(List<ulong> _into)
    {
        _into.Clear();
        _into.AddRange(_order);
        Clear();
    }

    public void Clear()
    {
        _order.Clear();
        _nodes.Clear();
    }
}
