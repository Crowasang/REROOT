using System.Collections.Generic;
using UnityEngine;

// 유물 나무 자리 계산(순수). 숲 시드·유물 번호로 각도를 정하고, 설정 거리 근처의 가장 가까운 실제 나무 자리를 고른다.
// 저장도 전송도 없이 모든 컴퓨터에서 같은 답이 나온다(ForestPlacement와 같은 해시).
public static class RelicLayout
{
    private const int SALT_RELIC_ANGLE = 101;

    /// <summary>유물 i의 자리 번호(설정 순서, 서로 다름, 모두 존재). 설정이 없거나 비면 빈 배열.</summary>
    public static int[] Compute(ForestGrid _grid, int _seed, RelicSettings _settings)
    {
        if (_grid == null || _settings == null || _settings.Relics.Count == 0)
        {
            return System.Array.Empty<int>();
        }

        int _count = _settings.Relics.Count;
        var _slots = new int[_count];
        var _used = new HashSet<int>();
        var _buffer = new List<int>();
        for (int i = 0; i < _count; i++)
        {
            float _angle = ForestPlacement.Hash(_seed, i, SALT_RELIC_ANGLE) / (float)uint.MaxValue * Mathf.PI * 2f;
            Vector3 _target = ClampInside(_grid, new Vector3(Mathf.Cos(_angle), 0f, Mathf.Sin(_angle)) * _settings.Relics[i].Distance);
            _slots[i] = Nearest(_grid, _target, _used, _buffer);
            _used.Add(_slots[i]);
        }

        return _slots;
    }

    // 숲 격자 밖이면 같은 방향으로 격자 안까지 당긴다.
    private static Vector3 ClampInside(ForestGrid _grid, Vector3 _point)
    {
        float _half = _grid.Area.extents.x - _grid.Spacing;
        float _largest = Mathf.Max(Mathf.Abs(_point.x), Mathf.Abs(_point.z));
        return _largest > _half && _largest > 0f ? _point * (_half / _largest) : _point;
    }

    // 목표점에서 반지름을 두 배씩 넓혀 가며 아직 안 쓴 가장 가까운 자리를 찾는다.
    private static int Nearest(ForestGrid _grid, Vector3 _target, HashSet<int> _used, List<int> _buffer)
    {
        float _limit = _grid.Area.size.x;
        for (float _radius = _grid.Spacing; ; _radius *= 2f)
        {
            _grid.QuerySlots(_target, _radius, _buffer);
            int _best = -1;
            float _bestSqr = float.MaxValue;
            foreach (int _slot in _buffer)
            {
                if (_used.Contains(_slot))
                {
                    continue;
                }

                Vector2 _center = _grid.CellCenter(_slot);
                float _sqr = (_center.x - _target.x) * (_center.x - _target.x) + (_center.y - _target.z) * (_center.y - _target.z);
                if (_sqr < _bestSqr)
                {
                    _bestSqr = _sqr;
                    _best = _slot;
                }
            }

            if (_best >= 0 || _radius > _limit)
            {
                return _best;
            }
        }
    }
}
