using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 100만 그루 숲의 자리 격자. 오브젝트 없이 번호만으로 나무 자리를 말한다.
// 한 변 N칸(홀수)의 정사각형 격자를 가운데에 두고, 가운데 비움 반지름 안은 비운다.
// 목표보다 많은 자리는 가장 바깥 고리에서 각도 순으로 빼서 나무 수를 정확히 목표에 맞춘다.
// 자리 번호 = 칸(청크) 번호 × 칸당 자리 수 + 칸 안 순서(행 우선). 같은 칸의 나무는 번호가 이어져 칸 단위로 다루기 쉽다.
public sealed class ForestGrid
{
    private readonly int _side;
    private readonly int _chunkCells;
    private readonly Vector2 _origin;
    private readonly BitArray _exists;

    public int SlotCount { get; }
    public int TreeCount { get; }
    public int ChunksPerSide { get; }
    public int SlotsPerChunk { get; }
    /// <summary>칸(청크) 한 변의 자리 수. 칸 안 번호는 행(z) 우선이다.</summary>
    public int CellsPerChunk => _chunkCells;
    public float Spacing { get; }

    /// <summary>격자 전체가 덮는 바닥 범위(칸 중심 기준 ± 간격 절반). 높이는 0.</summary>
    public Bounds Area { get; }

    public ForestGrid(int _treeGoal, float _spacing, int _chunkCells, float _clearRadius, Vector2 _center)
    {
        if (_treeGoal < 1 || _spacing <= 0f || _chunkCells < 1)
        {
            throw new ArgumentException("[ForestGrid] 목표·간격·칸 크기는 0보다 커야 한다.");
        }

        Spacing = _spacing;
        this._chunkCells = _chunkCells;
        SlotsPerChunk = _chunkCells * _chunkCells;

        _side = PickSide(_treeGoal, _spacing, _clearRadius);
        ChunksPerSide = (_side + _chunkCells - 1) / _chunkCells;
        SlotCount = ChunksPerSide * ChunksPerSide * SlotsPerChunk;

        float _half = (_side - 1) * 0.5f * _spacing;
        _origin = _center - new Vector2(_half, _half);
        float _width = _side * _spacing;
        Area = new Bounds(new Vector3(_center.x, 0f, _center.y), new Vector3(_width, 0f, _width));

        _exists = new BitArray(SlotCount);
        int _count = 0;
        for (int _z = 0; _z < _side; _z++)
        {
            for (int _x = 0; _x < _side; _x++)
            {
                if (!IsCleared(_x, _z, _clearRadius))
                {
                    _exists[SlotOf(_x, _z)] = true;
                    _count++;
                }
            }
        }

        _count -= TrimOuterRing(_count - _treeGoal);
        TreeCount = _count;
    }

    public bool Exists(int _slot)
    {
        return _slot >= 0 && _slot < SlotCount && _exists[_slot];
    }

    /// <summary>자리의 칸 중심(바닥 XZ). 흔들림 없는 기준 위치다.</summary>
    public Vector2 CellCenter(int _slot)
    {
        CellOf(_slot, out int _x, out int _z);
        return _origin + new Vector2(_x, _z) * Spacing;
    }

    /// <summary>바닥 위치가 놓인 칸(청크)의 가로·세로 번호. 격자 밖이면 0보다 작거나 ChunksPerSide 이상이다.</summary>
    public Vector2Int ChunkCellAt(Vector3 _position)
    {
        float _size = _chunkCells * Spacing;
        float _edge = Spacing * 0.5f;
        return new Vector2Int(
            Mathf.FloorToInt((_position.x - _origin.x + _edge) / _size),
            Mathf.FloorToInt((_position.z - _origin.y + _edge) / _size));
    }

    /// <summary>나무가 빽빽할 때, 칸(청크)까지의 거리가 반지름 안인 칸들에 드는 자리 수(평균).</summary>
    public int SlotsInReach(float _radius)
    {
        // 반지름 원을 칸 하나만큼 넓힌 모양(네모 + 네 변 띠 + 원)의 넓이를 나무 한 자리 넓이로 나눈다.
        float _size = _chunkCells * Spacing;
        float _area = _size * _size + 4f * _size * _radius + Mathf.PI * _radius * _radius;
        return Mathf.RoundToInt(_area / (Spacing * Spacing));
    }

    public int ChunkOf(int _slot)
    {
        return _slot / SlotsPerChunk;
    }

    public int FirstSlotOfChunk(int _chunk)
    {
        return _chunk * SlotsPerChunk;
    }

    /// <summary>칸(청크)이 덮는 바닥 범위. 높이는 0이라 그리는 쪽에서 나무 높이만큼 늘려 쓴다.</summary>
    public Bounds ChunkBounds(int _chunk)
    {
        int _chunkX = _chunk % ChunksPerSide;
        int _chunkZ = _chunk / ChunksPerSide;
        float _size = _chunkCells * Spacing;
        Vector2 _min = _origin + new Vector2(_chunkX, _chunkZ) * _size - Vector2.one * (Spacing * 0.5f);
        Vector2 _middle = _min + Vector2.one * (_size * 0.5f);
        return new Bounds(new Vector3(_middle.x, 0f, _middle.y), new Vector3(_size, 0f, _size));
    }

    /// <summary>
    /// 중심에서 반지름(+간격 절반) 안에 칸 중심이 있는 존재하는 자리를 모은다. 결과는 먼저 비운다.
    /// 격자 밖이면 빈 결과, 경계에 걸치면 안쪽 자리만 돌려준다.
    /// </summary>
    public void QuerySlots(Vector3 _center, float _radius, List<int> _results)
    {
        _results.Clear();

        float _limit = _radius + Spacing * 0.5f;
        int _minX = Mathf.Max(0, Mathf.FloorToInt((_center.x - _limit - _origin.x) / Spacing));
        int _maxX = Mathf.Min(_side - 1, Mathf.CeilToInt((_center.x + _limit - _origin.x) / Spacing));
        int _minZ = Mathf.Max(0, Mathf.FloorToInt((_center.z - _limit - _origin.y) / Spacing));
        int _maxZ = Mathf.Min(_side - 1, Mathf.CeilToInt((_center.z + _limit - _origin.y) / Spacing));

        float _limitSqr = _limit * _limit;
        for (int _z = _minZ; _z <= _maxZ; _z++)
        {
            for (int _x = _minX; _x <= _maxX; _x++)
            {
                float _dx = _origin.x + _x * Spacing - _center.x;
                float _dz = _origin.y + _z * Spacing - _center.z;
                if (_dx * _dx + _dz * _dz > _limitSqr)
                {
                    continue;
                }

                int _slot = SlotOf(_x, _z);
                if (_exists[_slot])
                {
                    _results.Add(_slot);
                }
            }
        }
    }

    // 한 변 N(홀수): N×N에서 가운데 비움을 뺀 수가 목표 이상인 가장 작은 값.
    private static int PickSide(int _treeGoal, float _spacing, float _clearRadius)
    {
        int _side = Mathf.Max(1, (int)Math.Sqrt(_treeGoal));
        if (_side % 2 == 0)
        {
            _side--;
        }

        while ((long)_side * _side - CountCleared(_side, _spacing, _clearRadius) < _treeGoal)
        {
            _side += 2;
        }

        return _side;
    }

    private static int CountCleared(int _side, float _spacing, float _clearRadius)
    {
        int _half = (_side - 1) / 2;
        int _reach = Mathf.Min(_half, Mathf.CeilToInt(_clearRadius / _spacing));
        float _clearSqr = _clearRadius * _clearRadius;
        int _count = 0;
        for (int _z = -_reach; _z <= _reach; _z++)
        {
            for (int _x = -_reach; _x <= _reach; _x++)
            {
                if ((_x * _x + _z * _z) * _spacing * _spacing < _clearSqr)
                {
                    _count++;
                }
            }
        }

        return _count;
    }

    private bool IsCleared(int _x, int _z, float _clearRadius)
    {
        int _half = (_side - 1) / 2;
        float _dx = (_x - _half) * Spacing;
        float _dz = (_z - _half) * Spacing;
        return _dx * _dx + _dz * _dz < _clearRadius * _clearRadius;
    }

    // 가장 바깥 고리 자리를 각도 순으로 정렬해 앞에서부터 뺀다. 뺀 수를 돌려준다.
    private int TrimOuterRing(int _excess)
    {
        if (_excess <= 0)
        {
            return 0;
        }

        int _half = (_side - 1) / 2;
        var _ring = new List<(float Angle, int Slot)>(_side * 4);
        for (int _z = 0; _z < _side; _z++)
        {
            for (int _x = 0; _x < _side; _x++)
            {
                int _dx = _x - _half;
                int _dz = _z - _half;
                if (Mathf.Max(Mathf.Abs(_dx), Mathf.Abs(_dz)) == _half)
                {
                    _ring.Add((Mathf.Atan2(_dz, _dx), SlotOf(_x, _z)));
                }
            }
        }

        _ring.Sort((_a, _b) => _a.Angle.CompareTo(_b.Angle));
        int _removed = 0;
        for (int _i = 0; _i < _ring.Count && _removed < _excess; _i++)
        {
            if (_exists[_ring[_i].Slot])
            {
                _exists[_ring[_i].Slot] = false;
                _removed++;
            }
        }

        return _removed;
    }

    private int SlotOf(int _x, int _z)
    {
        int _chunk = (_z / _chunkCells) * ChunksPerSide + _x / _chunkCells;
        int _local = (_z % _chunkCells) * _chunkCells + _x % _chunkCells;
        return _chunk * SlotsPerChunk + _local;
    }

    private void CellOf(int _slot, out int _x, out int _z)
    {
        int _chunk = _slot / SlotsPerChunk;
        int _local = _slot % SlotsPerChunk;
        _x = (_chunk % ChunksPerSide) * _chunkCells + _local % _chunkCells;
        _z = (_chunk / ChunksPerSide) * _chunkCells + _local / _chunkCells;
    }
}
