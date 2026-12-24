using System;
using R3;
using UnityEngine;

// 서버 전용. 일꾼이 벨 나무를 찾아 예약한다: 서 있고, 예약 안 됐고, 유물이 아닌 나무 중 수평 거리가 가장 가까운 것.
// 숲은 가운데부터 비어서 후반에는 가장 가까운 나무가 수백 m 밖이다. 반지름을 넓혀 가며 나무를 모두 훑으면
// 한 번에 100ms 가까이 걸리므로, 칸(청크)을 가까운 고리부터 보고 다 쓰러진 칸은 통째로 건너뛴다.
// 나무는 다시 자라지 않으므로 한 번 빈 칸은 기억해 두고(숲을 새로 깔면 잊는다) 다음부터 들여다보지 않는다.
public sealed class CrewTreeFinder : IDisposable
{
    private readonly IForest _forest;
    private readonly ICrewRoster _roster;
    private readonly CrewSettings _settings;
    private readonly bool[] _emptyChunks;
    private readonly IDisposable _subscription;

    public CrewTreeFinder(IForest _forest, ICrewRoster _roster, CrewSettings _settings)
    {
        this._forest = _forest;
        this._roster = _roster;
        this._settings = _settings;
        _emptyChunks = new bool[_forest.Grid.ChunksPerSide * _forest.Grid.ChunksPerSide];
        _subscription = _forest.OnSpawned.Subscribe(_ => Array.Clear(_emptyChunks, 0, _emptyChunks.Length));
    }

    public void Dispose()
    {
        _subscription.Dispose();
    }

    /// <summary>_from에서 가장 가까운, 서 있고 예약 안 된 나무를 찾아 예약한다. 없으면 false.</summary>
    public bool TryAssign(Vector3 _from, out int _index)
    {
        _index = -1;
        ForestGrid _grid = _forest.Grid;
        Vector2Int _middle = _grid.ChunkCellAt(_from);
        float _chunkSize = _grid.ChunkBounds(0).size.x;
        float _best = _settings.MaxSearchRadius * _settings.MaxSearchRadius;
        for (int _ring = 0; ; _ring++)
        {
            // 이 고리의 칸은 아무리 가까워도 (고리 - 1)칸만큼 떨어져 있다.
            float _nearest = Mathf.Max(0, _ring - 1) * _chunkSize;
            if (_nearest * _nearest > _best)
            {
                break;
            }

            for (int _z = -_ring; _z <= _ring; _z++)
            {
                // 고리의 위·아래 줄은 모두, 가운데 줄은 양 끝 칸만 본다.
                int _step = _ring == 0 || Mathf.Abs(_z) == _ring ? 1 : _ring * 2;
                for (int _x = -_ring; _x <= _ring; _x += _step)
                {
                    SearchChunk(_middle.x + _x, _middle.y + _z, _from, ref _best, ref _index);
                }
            }
        }

        return _index >= 0 && _roster.TryReserve(_index);
    }

    private void SearchChunk(int _chunkX, int _chunkZ, Vector3 _from, ref float _best, ref int _index)
    {
        ForestGrid _grid = _forest.Grid;
        if (_chunkX < 0 || _chunkZ < 0 || _chunkX >= _grid.ChunksPerSide || _chunkZ >= _grid.ChunksPerSide)
        {
            return;
        }

        int _chunk = _chunkZ * _grid.ChunksPerSide + _chunkX;
        if (_emptyChunks[_chunk])
        {
            return;
        }

        ForestState _state = _forest.State;
        int _end = _grid.FirstSlotOfChunk(_chunk) + _grid.SlotsPerChunk;
        int _first = _end - _grid.SlotsPerChunk;
        if (_state.NextNotFelled(_first, _end) >= _end)
        {
            _emptyChunks[_chunk] = true;
            return;
        }

        var _floor = new Vector3(_from.x, 0f, _from.z);
        // 나무는 흔들려도(간격 절반까지) 자기 칸 안에 있다.
        if (_grid.ChunkBounds(_chunk).SqrDistance(_floor) > _best)
        {
            return;
        }

        float _reach = ReachOf(_best);
        // 숲 가장자리에 걸친 칸이 백 개가 넘어, 자리 가운데까지 거리(더하기·곱하기뿐)로 먼저 거르고 남은 것만 나무 상태와 배치를 본다.
        Vector2 _corner = _grid.CellCenter(_first);
        int _cells = _grid.CellsPerChunk;
        for (int _slot = _first; _slot < _end; _slot++)
        {
            int _row = (_slot - _first) / _cells;
            float _cellZ = _corner.y + _row * _grid.Spacing - _from.z;
            float _cellZSqr = _cellZ * _cellZ;
            if (_cellZSqr > _reach)
            {
                // 이 줄은 어디나 지금 답보다 멀다.
                _slot = _first + (_row + 1) * _cells - 1;
                continue;
            }

            float _cellX = _corner.x + (_slot - _first - _row * _cells) * _grid.Spacing - _from.x;
            if (_cellX * _cellX + _cellZSqr > _reach)
            {
                continue;
            }

            // 유물 나무는 플레이어가 찾는 순간을 맞이하게 일꾼은 고르지 않는다.
            if (_state.IsFelled(_slot) || !_grid.Exists(_slot) || _forest.IsRelic(_slot) || _roster.Reserved.Contains(_slot))
            {
                continue;
            }

            Vector3 _position = _forest.PlacementOf(_slot).Position;
            float _dx = _position.x - _from.x;
            float _dz = _position.z - _from.z;
            float _distance = _dx * _dx + _dz * _dz;
            if (_distance < _best || (_distance == _best && _slot < _index))
            {
                _best = _distance;
                _index = _slot;
                _reach = ReachOf(_best);
            }
        }
    }

    // 나무는 칸 가운데에서 간격 절반까지 흔들린다. 칸 가운데가 이 거리(제곱)보다 멀면 답이 될 수 없다.
    private float ReachOf(float _bestSqr)
    {
        float _reach = Mathf.Sqrt(_bestSqr) + _forest.Grid.Spacing * 0.5f;
        return _reach * _reach;
    }
}
