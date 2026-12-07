using System.Collections.Generic;
using UnityEngine;

// 번개 대상 고르기. 반경 안의 후보를 바닥(XZ) 거리로 가까운 순으로 최대 개수까지 결과에 담는다(후보 인덱스).
public static class LightningTargets
{
    public static void Pick(IReadOnlyList<Vector3> _candidates, Vector3 _origin, float _radius, int _maxCount, List<int> _results)
    {
        _results.Clear();
        float _radiusSqr = _radius * _radius;
        for (int i = 0; i < _candidates.Count; i++)
        {
            float _distance = FlatSqrDistance(_candidates[i], _origin);
            if (_distance > _radiusSqr)
            {
                continue;
            }

            // 거리 순으로 끼워 넣는다(후보가 적어 정렬 비용은 작다).
            int _index = _results.Count;
            while (_index > 0 && FlatSqrDistance(_candidates[_results[_index - 1]], _origin) > _distance)
            {
                _index--;
            }

            if (_index >= _maxCount)
            {
                continue;
            }

            _results.Insert(_index, i);
            if (_results.Count > _maxCount)
            {
                _results.RemoveAt(_results.Count - 1);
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
