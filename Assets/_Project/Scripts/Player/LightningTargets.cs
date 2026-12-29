using System.Collections.Generic;
using UnityEngine;

// 번개 대상 고르기(순수). 거리는 모두 바닥(XZ) 거리이고, 결과에는 후보 인덱스를 담는다.
public static class LightningTargets
{
    // 한 번 고르는 동안만 쓰는 작업대(서버 메인 스레드에서만 부른다). 휘두를 때마다 새로 만들지 않는다.
    private static readonly List<(bool IsFront, float Distance, int Index)> _ordered = new();
    private static readonly HashSet<int> _used = new();

    /// <summary>
    /// 이미 휘두른 범위(innerRadius) 바깥, outerRadius 안의 후보를 앞쪽 먼저, 가까운 순으로 고른다.
    /// 번개끼리 spacing보다 가까이 떨어지지 않게 해서 서로 다른 자리를 비운다.
    /// </summary>
    public static void PickOutside(IReadOnlyList<Vector3> _candidates, Vector3 _origin, Vector3 _forward, float _innerRadius, float _outerRadius, float _spacing, int _maxCount, List<int> _results)
    {
        _results.Clear();
        _ordered.Clear();
        float _innerSqr = _innerRadius * _innerRadius;
        float _outerSqr = _outerRadius * _outerRadius;
        float _spacingSqr = _spacing * _spacing;
        for (int i = 0; i < _candidates.Count; i++)
        {
            Vector3 _candidate = _candidates[i];
            float _distance = FlatSqrDistance(_candidate, _origin);
            if (_distance <= _innerSqr || _distance > _outerSqr)
            {
                continue;
            }

            bool _isFront = (_candidate.x - _origin.x) * _forward.x + (_candidate.z - _origin.z) * _forward.z >= 0f;
            _ordered.Add((_isFront, _distance, i));
        }

        // 한 번 줄 세워 두면 앞에서부터 간격만 보며 고르면 된다.
        _ordered.Sort(static (_a, _b) => _a.IsFront != _b.IsFront
            ? (_a.IsFront ? -1 : 1)
            : _a.Distance != _b.Distance ? _a.Distance.CompareTo(_b.Distance) : _a.Index.CompareTo(_b.Index));
        for (int i = 0; i < _ordered.Count && _results.Count < _maxCount; i++)
        {
            if (!IsTaken(_candidates, _results, _ordered[i].Index, _spacingSqr))
            {
                _results.Add(_ordered[i].Index);
            }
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
        _used.Clear();
        for (int i = 0; i < _struck.Count; i++)
        {
            _used.Add(_struck[i]);
        }

        float _radiusSqr = _radius * _radius;
        for (int _order = 0; _order < _struck.Count; _order++)
        {
            int _source = _struck[_order];
            Vector3 _center = _candidates[_source];
            int _best = -1;
            float _bestDistance = _radiusSqr;
            for (int i = 0; i < _candidates.Count; i++)
            {
                float _distance = FlatSqrDistance(_candidates[i], _center);
                if (_distance <= _bestDistance && !_used.Contains(i))
                {
                    _best = i;
                    _bestDistance = _distance;
                }
            }

            if (_best >= 0)
            {
                _used.Add(_best);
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

    private static float FlatSqrDistance(Vector3 _a, Vector3 _b)
    {
        float _x = _a.x - _b.x;
        float _z = _a.z - _b.z;
        return _x * _x + _z * _z;
    }
}
