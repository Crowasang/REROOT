using System;
using System.Collections.Generic;

// 개발용(에디터 전용): 숲 가운데에서 가까운 순서로 정해진 수만큼 쓰러뜨린 쓰러짐 비트를 만든다.
// 플레이어가 가운데에서 밖으로 베어 나가는 모양을 흉내 낸다. 새로 쓰러진 유물의 씨앗만 더한다(이미 쓰러진 유물은 세이브에서 받았다).
public static class DevForestCut
{
    public readonly struct Result
    {
        public readonly byte[] FelledBits;
        public readonly int AddedSeeds;

        public Result(byte[] _felledBits, int _addedSeeds)
        {
            FelledBits = _felledBits;
            AddedSeeds = _addedSeeds;
        }
    }

    /// <summary>가까운 순서로 _count그루를 쓰러뜨린 비트(나머지는 서 있음)와 새로 쓰러진 유물 씨앗 합.</summary>
    public static Result Cut(Forest _forest, int _count)
    {
        ForestGrid _grid = _forest.Grid;
        List<(float distance, int slot)> _slots = new(_grid.TreeCount);
        for (int i = 0; i < _grid.SlotCount; i++)
        {
            if (_grid.Exists(i))
            {
                _slots.Add((_grid.CellCenter(i).sqrMagnitude, i));
            }
        }

        _slots.Sort((_a, _b) => _a.distance != _b.distance ? _a.distance.CompareTo(_b.distance) : _a.slot.CompareTo(_b.slot));

        byte[] _bits = new byte[(_grid.SlotCount + 7) / 8];
        int _addedSeeds = 0;
        int _limit = Math.Min(Math.Max(0, _count), _slots.Count);
        for (int i = 0; i < _limit; i++)
        {
            int _slot = _slots[i].slot;
            _bits[_slot >> 3] |= (byte)(1 << (_slot & 7));
            if (_forest.IsRelic(_slot) && !_forest.State.IsFelled(_slot))
            {
                _addedSeeds += _forest.RelicSeedsOf(_slot);
            }
        }

        return new Result(_bits, _addedSeeds);
    }
}
