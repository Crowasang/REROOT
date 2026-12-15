using System;
using System.Collections.Generic;
using UnityEngine;

// 일꾼이 벨 나무 고르기(순수). 예약 안 된 후보 중 수평(xz) 거리가 가장 가까운 것, 같은 거리면 번호가 작은 것.
public static class CrewTargetPicker
{
    /// <summary>고를 나무가 없거나 전부 예약돼 있으면 false.</summary>
    public static bool TryPick(Vector3 _from, IReadOnlyList<int> _candidates, Func<int, Vector3> _positionOf, ICollection<int> _reserved, out int _index)
    {
        _index = -1;
        float _best = float.MaxValue;
        for (int i = 0; i < _candidates.Count; i++)
        {
            int _candidate = _candidates[i];
            if (_reserved.Contains(_candidate))
            {
                continue;
            }

            Vector3 _position = _positionOf(_candidate);
            float _dx = _position.x - _from.x;
            float _dz = _position.z - _from.z;
            float _distance = _dx * _dx + _dz * _dz;
            if (_distance < _best || (_distance == _best && _candidate < _index))
            {
                _best = _distance;
                _index = _candidate;
            }
        }

        return _index >= 0;
    }
}
