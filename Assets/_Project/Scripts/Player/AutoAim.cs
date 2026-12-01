using System.Collections.Generic;
using UnityEngine;

// 자동 조준 규칙. 지금 방향 앞에 맞을 대상이 있으면 그대로 두고,
// 없으면 후보 중 가장 가까운 대상 쪽(수평 방향)을 돌려준다. 후보가 없으면 지금 방향 그대로.
public static class AutoAim
{
    // 이보다 가까운 후보는 방향을 정할 수 없어서 건너뛴다.
    private const float MIN_DISTANCE_SQR = 0.0001f;

    public static Vector3 Choose(Vector3 _origin, Vector3 _facing, bool _hasTargetAhead, IReadOnlyList<Vector3> _candidates)
    {
        if (_hasTargetAhead)
        {
            return _facing;
        }

        Vector3 _best = _facing;
        float _bestDistanceSqr = float.MaxValue;
        foreach (Vector3 _candidate in _candidates)
        {
            Vector3 _offset = _candidate - _origin;
            _offset.y = 0f;
            float _distanceSqr = _offset.sqrMagnitude;
            if (_distanceSqr > MIN_DISTANCE_SQR && _distanceSqr < _bestDistanceSqr)
            {
                _bestDistanceSqr = _distanceSqr;
                _best = _offset.normalized;
            }
        }

        return _best;
    }
}
