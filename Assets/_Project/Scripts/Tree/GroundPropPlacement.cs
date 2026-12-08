using System;
using System.Collections.Generic;
using UnityEngine;

// 칸(청크)의 땅 소품 행렬을 seed와 자리 번호만으로 계산한다(저장·전송 없이 모든 컴퓨터에서 같다).
// 나무 자리마다 확률로 한 종류를 골라 그 나무 밑동 둘레에 놓고, 나무 없는 빈터에는 빈터용 종류만 놓는다.
// 쓰러진 나무와 상관없이 늘 같은 자리다(보이기 전용, 판정 없음).
public static class GroundPropPlacement
{
    private const int SALT_PICK = 101;
    private const int SALT_ANGLE = 102;
    private const int SALT_GAP = 103;
    private const int SALT_YAW = 104;
    private const int SALT_TILT_X = 105;
    private const int SALT_TILT_Z = 106;
    private const int SALT_SCALE = 107;

    // 이웃 줄기 검사용(메인 스레드 전용, 매번 할당하지 않게)
    private static readonly List<int> _neighbors = new();

    /// <summary>
    /// 칸의 소품 행렬을 종류별 목록에 채운다(목록은 먼저 비운다).
    /// 행렬 = 위치·방향·기울기·크기 × 종류별 모델 기준 행렬(kindLocals).
    /// </summary>
    public static void Build(
        int _chunk,
        ForestGrid _grid,
        int _seed,
        Func<int, TreePlacement> _placementOf,
        float _trunkRadius,
        IReadOnlyList<GroundPropKind> _kinds,
        IReadOnlyList<Matrix4x4> _kindLocals,
        List<Matrix4x4>[] _perKind)
    {
        foreach (List<Matrix4x4> _list in _perKind)
        {
            _list.Clear();
        }

        int _start = _grid.FirstSlotOfChunk(_chunk);
        int _end = _start + _grid.SlotsPerChunk;
        for (int _slot = _start; _slot < _end; _slot++)
        {
            bool _hasTree = _grid.Exists(_slot);
            int _kind = Pick(_kinds, Unit(_seed, _slot, SALT_PICK));
            if (_kind < 0 || (!_hasTree && !_kinds[_kind].InClearing))
            {
                continue;
            }

            GroundPropKind _prop = _kinds[_kind];
            float _angle = Unit(_seed, _slot, SALT_ANGLE) * Mathf.PI * 2f;
            var _direction = new Vector3(Mathf.Cos(_angle), 0f, Mathf.Sin(_angle));
            float _gap = Mathf.Lerp(_prop.MinRootGap, _prop.MaxRootGap, Unit(_seed, _slot, SALT_GAP));
            Vector3 _position;
            if (_hasTree)
            {
                TreePlacement _tree = _placementOf(_slot);
                _position = _tree.Position + _direction * (_trunkRadius * _tree.Scale + _gap);
            }
            else
            {
                Vector2 _cell = _grid.CellCenter(_slot);
                float _radius = Unit(_seed, _slot, SALT_GAP) * _grid.Spacing * 0.5f;
                _position = new Vector3(_cell.x, 0f, _cell.y) + _direction * _radius;
            }

            if (IsInsideTrunk(_position, _grid, _placementOf, _trunkRadius))
            {
                continue;
            }

            float _tiltX = (Unit(_seed, _slot, SALT_TILT_X) * 2f - 1f) * _prop.MaxTilt;
            float _tiltZ = (Unit(_seed, _slot, SALT_TILT_Z) * 2f - 1f) * _prop.MaxTilt;
            float _yaw = Unit(_seed, _slot, SALT_YAW) * 360f;
            float _scale = Mathf.Lerp(_prop.MinScale, _prop.MaxScale, Unit(_seed, _slot, SALT_SCALE));
            Matrix4x4 _matrix = Matrix4x4.TRS(_position, Quaternion.Euler(_tiltX, _yaw, _tiltZ), Vector3.one * _scale);
            _perKind[_kind].Add(_matrix * _kindLocals[_kind]);
        }
    }

    // 누적 확률로 한 종류를 고른다. 합을 넘으면 -1(이 자리는 비운다).
    private static int Pick(IReadOnlyList<GroundPropKind> _kinds, float _roll)
    {
        float _sum = 0f;
        for (int _kind = 0; _kind < _kinds.Count; _kind++)
        {
            _sum += _kinds[_kind].ChancePerSlot;
            if (_roll < _sum)
            {
                return _kind;
            }
        }

        return -1;
    }

    // 이웃 나무(지터로 가까워진 옆 자리 포함)의 줄기 안이면 놓지 않는다.
    private static bool IsInsideTrunk(Vector3 _position, ForestGrid _grid, Func<int, TreePlacement> _placementOf, float _trunkRadius)
    {
        _grid.QuerySlots(_position, _grid.Spacing, _neighbors);
        foreach (int _slot in _neighbors)
        {
            if (!_grid.Exists(_slot))
            {
                continue;
            }

            TreePlacement _tree = _placementOf(_slot);
            float _dx = _tree.Position.x - _position.x;
            float _dz = _tree.Position.z - _position.z;
            float _reach = _trunkRadius * _tree.Scale;
            if (_dx * _dx + _dz * _dz < _reach * _reach)
            {
                return true;
            }
        }

        return false;
    }

    // 0 이상 1 미만
    private static float Unit(int _seed, int _slot, int _salt)
    {
        return (ForestPlacement.Hash(_seed, _slot, _salt) >> 8) * (1f / 16777216f);
    }
}
