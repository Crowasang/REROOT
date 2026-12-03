using System.Collections.Generic;

// 서버에서 나무 한 그루의 쓰러짐을 한 번만 알리게 막는다. 숲을 새로 깔 때 Clear로 비운다.
public sealed class FelledGuard
{
    private readonly HashSet<int> _marked = new();

    /// <summary>이 번호를 처음 표시할 때만 true.</summary>
    public bool TryMark(int _treeIndex)
    {
        return _marked.Add(_treeIndex);
    }

    public void Clear()
    {
        _marked.Clear();
    }
}
