using System.Collections.Generic;
using UnityEngine;

// 번개 대상 고르기(순수). 거리는 모두 바닥(XZ) 거리이고, 결과에는 후보 인덱스를 담는다.
public static class LightningTargets
{
    /// <summary>
    /// 이미 휘두른 범위(innerRadius) 바깥, outerRadius 안의 후보를 앞쪽 먼저, 가까운 순으로 고른다.
    /// 번개끼리 spacing보다 가까이 떨어지지 않게 해서 서로 다른 자리를 비운다.
    /// </summary>
    public static void PickOutside(IReadOnlyList<Vector3> _candidates, Vector3 _origin, Vector3 _forward, float _innerRadius, float _outerRadius, float _spacing, int _maxCount, List<int> _results)
    {
        _results.Clear();
        float _innerSqr = _innerRadius * _innerRadius;
        float _outerSqr = _outerRadius * _outerRadius;
        float _spacingSqr = _spacing * _spacing;
        while (_results.Count < _maxCount)
        {
            int _best = -1;
            bool _isBestFront = false;
            float _bestDistance = 0f;
            for (int i = 0; i < _candidates.Count; i++)
            {
                float _distance = FlatSqrDistance(_candidates[i], _origin);
                if (_distance <= _innerSqr || _distance > _outerSqr)
                {
                    continue;
                }

                Vector3 _offset = _candidates[i] - _origin;
                bool _isFront = _offset.x * _forward.x + _offset.z * _forward.z >= 0f;
                bool _isBetter = _best < 0 || (_isFront != _isBestFront ? _isFront : _distance < _bestDistance);
                if (!_isBetter || IsTaken(_candidates, _results, i, _spacingSqr))
                {
                    continue;
                }

                _best = i;
                _isBestFront = _isFront;
                _bestDistance = _distance;
            }

            if (_best < 0)
            {
                return;
            }

            _results.Add(_best);
        }
    }

    /// <summary>
    /// 번개 튀기기: 맞은 후보(struck)마다 아직 안 맞은 가장 가까운 후보 하나로 튄다(반경 안, 한 후보는 한 번만).
    /// results에 튄 대상, from에 어디서 튀었는지(맞은 후보 인덱스)를 같은 순서로 담는다.
    /// </summary>
    public static void PickChain(IReadOnlyList<Vector3> _candidates, IReadOnlyList<int> _struck, float _radius, List<int> _results, List<int> _from)
    {
        _results.Clear();
        _from.Clear();
        float _radiusSqr = _radius * _radius;
        foreach (int _source in _struck)
        {
            int _best = -1;
            float _bestDistance = _radiusSqr;
            for (int i = 0; i < _candidates.Count; i++)
            {
                if (Contains(_struck, i) || _results.Contains(i))
                {
                    continue;
                }

                float _distance = FlatSqrDistance(_candidates[i], _candidates[_source]);
                if (_distance <= _bestDistance)
                {
                    _best = i;
                    _bestDistance = _distance;
                }
            }

            if (_best >= 0)
            {
                _results.Add(_best);
                _from.Add(_source);
            }
        }
    }

    private static bool IsTaken(IReadOnlyList<Vector3> _candidates, List<int> _picked, int _index, float _spacingSqr)
    {
        foreach (int _other in _picked)
        {
            if (_other == _index || FlatSqrDistance(_candidates[_other], _candidates[_index]) < _spacingSqr)
            {
                return true;
            }
        }

        return false;
    }

    private static bool Contains(IReadOnlyList<int> _list, int _value)
    {
        for (int i = 0; i < _list.Count; i++)
        {
            if (_list[i] == _value)
            {
                return true;
            }
        }

        return false;
    }

    private static float FlatSqrDistance(Vector3 _a, Vector3 _b)
    {
        float _x = _a.x - _b.x;
        float _z = _a.z - _b.z;
        return _x * _x + _z * _z;
    }
}
