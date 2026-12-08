using System;
using System.Collections.Generic;
using UnityEngine;

// 칸(청크)별 땅 소품 행렬 목록. 소품은 쓰러짐과 상관없이 늘 같아 칸마다 한 번만 만든다.
// 멀어진 칸은 버리고, 버린 목록은 다른 칸에 다시 써서 매번 할당하지 않는다.
public sealed class GroundPropCache
{
    private readonly int _kindCount;
    private readonly Dictionary<int, List<Matrix4x4>[]> _entries = new();
    private readonly Stack<List<Matrix4x4>> _spareLists = new();
    private readonly List<int> _keyBuffer = new();

    public GroundPropCache(int _kindCount)
    {
        this._kindCount = Mathf.Max(1, _kindCount);
    }

    /// <summary>
    /// 그리기 전 준비. 아직 없고 예산이 남았으면 build로 만들고 예산을 하나 쓴다. 그릴 목록이 있으면 true.
    /// </summary>
    public bool TryPrepare(int _chunk, ref int _budget, Action<int, List<Matrix4x4>[]> _build)
    {
        if (_entries.ContainsKey(_chunk))
        {
            return true;
        }

        if (_budget <= 0)
        {
            return false;
        }

        _budget--;
        var _perKind = new List<Matrix4x4>[_kindCount];
        for (int _kind = 0; _kind < _kindCount; _kind++)
        {
            _perKind[_kind] = _spareLists.Count > 0 ? _spareLists.Pop() : new List<Matrix4x4>();
            _perKind[_kind].Clear();
        }

        _build(_chunk, _perKind);
        _entries[_chunk] = _perKind;
        return true;
    }

    public bool TryGet(int _chunk, out List<Matrix4x4>[] _perKind)
    {
        return _entries.TryGetValue(_chunk, out _perKind);
    }

    /// <summary>shouldRelease가 true인 칸을 모두 버린다.</summary>
    public void ReleaseWhere(Func<int, bool> _shouldRelease)
    {
        _keyBuffer.Clear();
        foreach (int _chunk in _entries.Keys)
        {
            if (_shouldRelease(_chunk))
            {
                _keyBuffer.Add(_chunk);
            }
        }

        foreach (int _chunk in _keyBuffer)
        {
            foreach (List<Matrix4x4> _list in _entries[_chunk])
            {
                _list.Clear();
                _spareLists.Push(_list);
            }

            _entries.Remove(_chunk);
        }

        _keyBuffer.Clear();
    }
}
