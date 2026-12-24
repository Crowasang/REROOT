using System;
using System.Collections.Generic;

// 숲의 상태. 쓰러진 나무는 비트 하나(100만 그루 = 125KB), 맞았지만 서 있는 나무만 남은 체력을 사전에 든다.
// 손대지 않은 나무는 아무것도 들지 않는다(체력 = 최대 체력).
public sealed class ForestState
{
    private readonly byte[] _felledBits;
    private readonly Dictionary<int, int> _damaged = new();

    public int SlotCount { get; }
    public int FelledCount { get; private set; }

    /// <summary>맞았지만 서 있는 나무의 남은 체력(자리 번호 → 체력).</summary>
    public IReadOnlyDictionary<int, int> Damaged => _damaged;

    public ForestState(int _slotCount)
    {
        SlotCount = _slotCount;
        _felledBits = new byte[(_slotCount + 7) / 8];
    }

    public bool IsFelled(int _slot)
    {
        return _slot >= 0 && _slot < SlotCount && (_felledBits[_slot >> 3] & (1 << (_slot & 7))) != 0;
    }

    /// <summary>_slot부터 _end 앞까지에서 쓰러지지 않은 첫 자리. 모두 쓰러졌으면 _end. 다 쓰러진 바이트는 여덟 자리씩 건너뛴다. 원래 없는 자리는 쓰러진 적이 없으므로 걸린다.</summary>
    public int NextNotFelled(int _slot, int _end)
    {
        while (_slot < _end)
        {
            if ((_slot & 7) == 0 && _slot + 8 <= _end && _felledBits[_slot >> 3] == 0xFF)
            {
                _slot += 8;
            }
            else if (IsFelled(_slot))
            {
                _slot++;
            }
            else
            {
                return _slot;
            }
        }

        return _end;
    }

    public int GetHp(int _slot, int _maxHp)
    {
        if (IsFelled(_slot))
        {
            return 0;
        }

        return _damaged.TryGetValue(_slot, out int _hp) ? _hp : _maxHp;
    }

    /// <summary>체력을 깎는다. 이번 타격으로 쓰러지면 true. 이미 쓰러진 나무는 무시하고 false.</summary>
    public bool ApplyDamage(int _slot, int _damage, int _maxHp)
    {
        // 피해 0(일꾼의 빈 휘두르기)은 맞는 연출만 내고 체력표에는 남기지 않는다.
        if (_slot < 0 || _slot >= SlotCount || IsFelled(_slot) || _damage <= 0)
        {
            return false;
        }

        int _hp = GetHp(_slot, _maxHp) - Math.Max(0, _damage);
        if (_hp > 0)
        {
            _damaged[_slot] = _hp;
            return false;
        }

        _damaged.Remove(_slot);
        _felledBits[_slot >> 3] |= (byte)(1 << (_slot & 7));
        FelledCount++;
        return true;
    }

    /// <summary>연출 없이 남은 체력을 맞춘다(저장·스냅샷 복원). 0 이하는 무시한다.</summary>
    public void SetDamaged(int _slot, int _hp)
    {
        if (_slot < 0 || _slot >= SlotCount || IsFelled(_slot) || _hp <= 0)
        {
            return;
        }

        _damaged[_slot] = _hp;
    }

    public void Clear()
    {
        Array.Clear(_felledBits, 0, _felledBits.Length);
        _damaged.Clear();
        FelledCount = 0;
    }

    public byte[] GetFelledBits()
    {
        return (byte[])_felledBits.Clone();
    }

    /// <summary>쓰러짐 비트를 통째로 바꾼다. 길이가 다르면 겹치는 만큼만 쓴다. 쓰러진 수를 다시 센다.</summary>
    public void SetFelledBits(byte[] _bits)
    {
        Array.Clear(_felledBits, 0, _felledBits.Length);
        if (_bits != null)
        {
            Array.Copy(_bits, _felledBits, Math.Min(_bits.Length, _felledBits.Length));
        }

        // 자리 수를 넘는 마지막 바이트의 남는 비트는 지운다.
        int _tail = SlotCount & 7;
        if (_tail != 0 && _felledBits.Length > 0)
        {
            _felledBits[^1] &= (byte)((1 << _tail) - 1);
        }

        int _count = 0;
        foreach (byte _byte in _felledBits)
        {
            _count += PopCount(_byte);
        }

        FelledCount = _count;
        foreach (int _slot in new List<int>(_damaged.Keys))
        {
            if (IsFelled(_slot))
            {
                _damaged.Remove(_slot);
            }
        }
    }

    private static int PopCount(byte _value)
    {
        int _count = 0;
        while (_value != 0)
        {
            _value &= (byte)(_value - 1);
            _count++;
        }

        return _count;
    }
}
