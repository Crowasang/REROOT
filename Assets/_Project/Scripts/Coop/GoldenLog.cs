using System;
using System.Collections.Generic;
using UnityEngine;

// 황금 통나무 계산(순수). 가끔 휘두르기 한 번에 벤 목재의 값을 몇 배로 그 자리에서 준다.
public static class GoldenLog
{
    /// <summary>벤 나무 수 × 나무당 목재 × 목재당 골드 × 배수. 벤 나무가 있으면 적어도 1.</summary>
    public static long Gold(int _trees, int _woodPerTree, float _goldPerWood, float _multiplier)
    {
        if (_trees <= 0)
        {
            return 0L;
        }

        double _gold = (double)_trees * Mathf.Max(0, _woodPerTree) * Mathf.Max(0f, _goldPerWood) * Mathf.Max(0f, _multiplier);
        return Math.Max(1L, (long)Math.Round(_gold));
    }

    /// <summary>point에서 가장 가까운 자리. 목록이 비면 point.</summary>
    public static Vector3 Nearest(IReadOnlyList<Vector3> _positions, Vector3 _point)
    {
        Vector3 _nearest = _point;
        float _best = float.MaxValue;
        for (int i = 0; i < _positions.Count; i++)
        {
            float _distance = (_positions[i] - _point).sqrMagnitude;
            if (_distance < _best)
            {
                _best = _distance;
                _nearest = _positions[i];
            }
        }

        return _nearest;
    }
}
