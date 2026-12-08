using System;
using System.Collections.Generic;
using UnityEngine;

// 칸(청크)별 인스턴싱 행렬 목록. 나무 종류마다 한 목록이고, 서 있고 근처 오브젝트가 아닌 나무만 담는다.
// 칸이 보이는 거리로 들어오거나, 그 칸에서 나무가 쓰러지거나, 근처 집합이 바뀔 때만 다시 만든다.
// 버린 목록은 모아 두었다가 다른 칸에 다시 써서 매번 할당하지 않는다.
public sealed class ChunkInstanceCache
{
    private sealed class Entry
    {
        public List<Matrix4x4>[] PerKind;
        public bool IsDirty;
    }

    private readonly int _kindCount;
    private readonly Dictionary<int, Entry> _entries = new();
    private readonly Stack<List<Matrix4x4>> _spareLists = new();
    private readonly List<int> _keyBuffer = new();

    public int Count => _entries.Count;

    public ChunkInstanceCache(int _kindCount)
    {
        this._kindCount = Mathf.Max(1, _kindCount);
    }

    /// <summary>
    /// 칸의 목록을 만든다. kindOf가 -1을 돌려주면 그 나무는 넣지 않는다.
    /// 행렬 = 나무 배치(위치·방향·크기) × 종류별 모델 기준 행렬(kindLocals).
    /// </summary>
    public void Build(
        int _chunk,
        ForestGrid _grid,
        ForestState _state,
        Func<int, TreePlacement> _placementOf,
        Func<TreePlacement, int> _kindOf,
        Func<int, bool> _isNear,
        IReadOnlyList<Matrix4x4> _kindLocals)
    {
        if (!_entries.TryGetValue(_chunk, out Entry _entry))
        {
            _entry = new Entry { PerKind = new List<Matrix4x4>[_kindCount] };
            for (int _kind = 0; _kind < _kindCount; _kind++)
            {
                _entry.PerKind[_kind] = _spareLists.Count > 0 ? _spareLists.Pop() : new List<Matrix4x4>(_grid.SlotsPerChunk);
            }

            _entries[_chunk] = _entry;
        }

        foreach (List<Matrix4x4> _list in _entry.PerKind)
        {
            _list.Clear();
        }

        int _start = _grid.FirstSlotOfChunk(_chunk);
        int _end = _start + _grid.SlotsPerChunk;
        for (int _slot = _start; _slot < _end; _slot++)
        {
            if (!_grid.Exists(_slot) || _state.IsFelled(_slot) || _isNear(_slot))
            {
                continue;
            }

            TreePlacement _placement = _placementOf(_slot);
            int _kindIndex = _kindOf(_placement);
            if (_kindIndex < 0 || _kindIndex >= _kindCount)
            {
                continue;
            }

            Matrix4x4 _root = Matrix4x4.TRS(_placement.Position, Quaternion.Euler(0f, _placement.Yaw, 0f), Vector3.one * _placement.Scale);
            _entry.PerKind[_kindIndex].Add(_root * _kindLocals[_kindIndex]);
        }

        _entry.IsDirty = false;
    }

    /// <summary>
    /// 그리기 전 준비. 다시 만들어야 하고 예산이 남았으면 만들고 예산을 하나 쓴다.
    /// 예산이 없으면 지난 목록을 그대로 두어(칸이 한 프레임 사라지지 않게) 그릴 목록이 있으면 true.
    /// </summary>
    public bool TryPrepare(
        int _chunk,
        ref int _budget,
        ForestGrid _grid,
        ForestState _state,
        Func<int, TreePlacement> _placementOf,
        Func<TreePlacement, int> _kindOf,
        Func<int, bool> _isNear,
        IReadOnlyList<Matrix4x4> _kindLocals)
    {
        if (NeedsBuild(_chunk) && _budget > 0)
        {
            _budget--;
            Build(_chunk, _grid, _state, _placementOf, _kindOf, _isNear, _kindLocals);
        }

        return _entries.ContainsKey(_chunk);
    }

    public bool TryGet(int _chunk, out IReadOnlyList<List<Matrix4x4>> _perKind)
    {
        if (_entries.TryGetValue(_chunk, out Entry _entry))
        {
            _perKind = _entry.PerKind;
            return true;
        }

        _perKind = null;
        return false;
    }

    /// <summary>아직 없거나 다시 만들어야 하면 true.</summary>
    public bool NeedsBuild(int _chunk)
    {
        return !_entries.TryGetValue(_chunk, out Entry _entry) || _entry.IsDirty;
    }

    public void MarkDirty(int _chunk)
    {
        if (_entries.TryGetValue(_chunk, out Entry _entry))
        {
            _entry.IsDirty = true;
        }
    }

    public void MarkAllDirty()
    {
        foreach (Entry _entry in _entries.Values)
        {
            _entry.IsDirty = true;
        }
    }

    public void Release(int _chunk)
    {
        if (!_entries.Remove(_chunk, out Entry _entry))
        {
            return;
        }

        foreach (List<Matrix4x4> _list in _entry.PerKind)
        {
            _list.Clear();
            _spareLists.Push(_list);
        }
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
            Release(_chunk);
        }

        _keyBuffer.Clear();
    }
}
