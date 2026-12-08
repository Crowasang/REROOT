using System.Collections.Generic;
using UnityEngine;

// 운반 드론 대상 고르기. 다른 드론이 맡지 않은 사람 중 가방이 가장 많은 사람, 가져갈 양은 가방 × 비율(올림). 순수 계산.
public static class HaulerTargeting
{
    /// <summary>가방이 비지 않았고 맡은 드론이 없는 사람 중 가장 많은 사람의 인덱스. 없으면 -1. 같으면 앞사람.</summary>
    public static int Pick(IReadOnlyList<int> _backpackCounts, IReadOnlyList<bool> _claimed)
    {
        int _best = -1;
        int _bestCount = 0;
        for (int i = 0; i < _backpackCounts.Count; i++)
        {
            bool _isClaimed = i < _claimed.Count && _claimed[i];
            if (_isClaimed || _backpackCounts[i] <= _bestCount)
            {
                continue;
            }

            _best = i;
            _bestCount = _backpackCounts[i];
        }

        return _best;
    }

    /// <summary>가방 수 × 비율(올림, 가방 수를 넘지 않음). 비율 0 이하면 0.</summary>
    public static int TakeAmount(int _backpackCount, float _ratio)
    {
        if (_backpackCount <= 0 || _ratio <= 0f)
        {
            return 0;
        }

        return Mathf.Min(_backpackCount, Mathf.CeilToInt(_backpackCount * Mathf.Min(_ratio, 1f) - 0.0001f));
    }

    /// <summary>가방에서 가져갈 수 있는 거리인지. 높이는 보지 않는다(내려오는 동안 플레이어가 움직여도 놓치지 않는다).</summary>
    public static bool IsInPickupRange(UnityEngine.Vector3 _drone, UnityEngine.Vector3 _player, float _radius)
    {
        float _dx = _drone.x - _player.x;
        float _dz = _drone.z - _player.z;
        return _dx * _dx + _dz * _dz <= _radius * _radius;
    }
}
