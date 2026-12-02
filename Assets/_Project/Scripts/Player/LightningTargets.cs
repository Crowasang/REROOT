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

    private static float FlatSqrDistance(Vector3 _a, Vector3 _b)
    {
        float _x = _a.x - _b.x;
        float _z = _a.z - _b.z;
        return _x * _x + _z * _z;
    }
}
