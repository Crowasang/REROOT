using System;
using System.Collections.Generic;

// 나무 타격 묶음(순수). 서버가 한 네트워크 틱 동안 준 타격을 모았다가 넣은 순서대로 덩어리째 꺼낸다.
// 한 번에 수십~수백 그루가 맞아도 RPC를 타격마다 보내지 않게 한다. 피해와 치명타는 int 하나로 묶는다(치명타면 ~피해).
public sealed class ForestHitBatch
{
    private readonly int _maxPerChunk;
    private readonly List<int> _indices = new();
    private readonly List<int> _packed = new();
    private int _readPosition;

    public ForestHitBatch(int _maxPerChunk)
    {
        this._maxPerChunk = Math.Max(1, _maxPerChunk);
    }

    public bool HasPending => _readPosition < _indices.Count;

    public void Add(int _index, int _damage, bool _isCritical)
    {
        _indices.Add(_index);
        _packed.Add(Pack(_damage, _isCritical));
    }

    /// <summary>남은 타격을 최대 덩어리 크기만큼 꺼낸다. 남은 게 없으면 false(다 꺼내면 안을 비운다).</summary>
    public bool TryDrainChunk(out int[] _chunkIndices, out int[] _chunkPacked)
    {
        if (!HasPending)
        {
            Clear();
            _chunkIndices = null;
            _chunkPacked = null;
            return false;
        }

        int _count = Math.Min(_maxPerChunk, _indices.Count - _readPosition);
        _chunkIndices = new int[_count];
        _chunkPacked = new int[_count];
        _indices.CopyTo(_readPosition, _chunkIndices, 0, _count);
        _packed.CopyTo(_readPosition, _chunkPacked, 0, _count);
        _readPosition += _count;
        if (!HasPending)
        {
            Clear();
        }

        return true;
    }

    public void Clear()
    {
        _indices.Clear();
        _packed.Clear();
        _readPosition = 0;
    }

    /// <summary>피해·치명타 → int 하나(치명타면 비트 반전이라 음수, 피해 0도 구분된다).</summary>
    public static int Pack(int _damage, bool _isCritical)
    {
        int _value = Math.Max(0, _damage);
        return _isCritical ? ~_value : _value;
    }

    public static void Unpack(int _packedValue, out int _damage, out bool _isCritical)
    {
        _isCritical = _packedValue < 0;
        _damage = _isCritical ? ~_packedValue : _packedValue;
    }
}
