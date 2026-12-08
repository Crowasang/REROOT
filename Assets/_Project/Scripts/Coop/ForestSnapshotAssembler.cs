using System;
using System.Collections.Generic;
using System.IO;

// 중간 참가 스냅샷(seed + 압축한 쓰러짐 비트 + 맞은 나무 체력)을 조각으로 나누고 받는 쪽에서 다시 모은다.
// 조각이 모이는 동안 온 타격은 보관했다가 스냅샷을 적용한 뒤 순서대로 적용한다.
// REROOT로 seed가 바뀌면 옛 seed 조각은 버린다.
public sealed class ForestSnapshotAssembler
{
    private readonly List<(int Index, int Damage, bool IsCritical)> _queuedHits = new();
    private byte[][] _parts;
    private int _received;

    public int Seed { get; private set; }
    public bool IsAssembling => _parts != null && !IsComplete;
    public bool IsComplete => _parts != null && _received == _parts.Length;

    /// <summary>새 스냅샷을 모으기 시작한다. 같은 seed로 이미 모으는 중이면 그대로 둔다.</summary>
    public void Begin(int _seed, int _partCount)
    {
        if (_parts != null && Seed == _seed && _parts.Length == _partCount)
        {
            return;
        }

        Seed = _seed;
        _parts = new byte[Math.Max(0, _partCount)][];
        _received = 0;
    }

    /// <summary>조각을 넣는다. 다른 seed, 범위 밖, 이미 받은 조각이면 버리고 false.</summary>
    public bool AddPart(int _seed, int _part, byte[] _data)
    {
        if (_parts == null || _seed != Seed || _part < 0 || _part >= _parts.Length || _parts[_part] != null || _data == null)
        {
            return false;
        }

        _parts[_part] = _data;
        _received++;
        return true;
    }

    public byte[] Combine()
    {
        int _length = 0;
        foreach (byte[] _part in _parts)
        {
            _length += _part.Length;
        }

        byte[] _result = new byte[_length];
        int _offset = 0;
        foreach (byte[] _part in _parts)
        {
            Buffer.BlockCopy(_part, 0, _result, _offset, _part.Length);
            _offset += _part.Length;
        }

        return _result;
    }

    /// <summary>모으기를 끝낸다(적용했거나 버릴 때).</summary>
    public void Reset()
    {
        _parts = null;
        _received = 0;
    }

    public void QueueHit(int _index, int _damage, bool _isCritical)
    {
        _queuedHits.Add((_index, _damage, _isCritical));
    }

    /// <summary>보관한 타격을 받은 순서대로 꺼내고 비운다.</summary>
    public IReadOnlyList<(int Index, int Damage, bool IsCritical)> TakeQueuedHits()
    {
        var _hits = new List<(int, int, bool)>(_queuedHits);
        _queuedHits.Clear();
        return _hits;
    }

    public void ClearQueuedHits()
    {
        _queuedHits.Clear();
    }

    /// <summary>압축한 쓰러짐 비트와 맞은 나무 체력을 한 덩어리로 묶는다.</summary>
    public static byte[] Pack(byte[] _encodedBits, IReadOnlyDictionary<int, int> _damaged)
    {
        using var _stream = new MemoryStream(_encodedBits.Length + _damaged.Count * 8 + 8);
        using var _writer = new BinaryWriter(_stream);
        _writer.Write(_encodedBits.Length);
        _writer.Write(_encodedBits);
        _writer.Write(_damaged.Count);
        foreach (KeyValuePair<int, int> _entry in _damaged)
        {
            _writer.Write(_entry.Key);
            _writer.Write(_entry.Value);
        }

        _writer.Flush();
        return _stream.ToArray();
    }

    /// <summary>Pack한 덩어리를 푼다. 깨진 데이터면 false.</summary>
    public static bool TryUnpack(byte[] _blob, out byte[] _encodedBits, out Dictionary<int, int> _damaged)
    {
        _encodedBits = null;
        _damaged = null;
        try
        {
            using var _reader = new BinaryReader(new MemoryStream(_blob));
            int _bitsLength = _reader.ReadInt32();
            if (_bitsLength < 0 || _bitsLength > _blob.Length)
            {
                return false;
            }

            _encodedBits = _reader.ReadBytes(_bitsLength);
            int _count = _reader.ReadInt32();
            if (_count < 0 || _count > _blob.Length / 8)
            {
                return false;
            }

            _damaged = new Dictionary<int, int>(_count);
            for (int _i = 0; _i < _count; _i++)
            {
                int _slot = _reader.ReadInt32();
                _damaged[_slot] = _reader.ReadInt32();
            }

            return _encodedBits.Length == _bitsLength;
        }
        catch (EndOfStreamException)
        {
            return false;
        }
    }

    /// <summary>덩어리를 partBytes 크기 조각으로 나눈다(빈 덩어리도 조각 하나).</summary>
    public static List<byte[]> Split(byte[] _blob, int _partBytes)
    {
        var _result = new List<byte[]>();
        int _size = Math.Max(1, _partBytes);
        for (int _offset = 0; _offset < _blob.Length || _result.Count == 0; _offset += _size)
        {
            int _length = Math.Min(_size, _blob.Length - _offset);
            byte[] _part = new byte[Math.Max(0, _length)];
            Buffer.BlockCopy(_blob, _offset, _part, 0, _part.Length);
            _result.Add(_part);
        }

        return _result;
    }
}
