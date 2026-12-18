using System.Collections.Generic;
using UnityEngine;

// 협동 인원 보정. 나무 체력을 늘리는 대신 받는 피해를 인원 배율로 나눈다.
// 체력을 바꾸지 않으므로 중간에 사람이 들어오거나 나가도 다음 타격부터 바로 맞는다.
public static class PlayerCountScaling
{
    /// <summary>1 + (호스트 외 인원 수 × 한 명당 비율). 한 명이면 1.</summary>
    public static float Multiplier(int _players, float _perExtraPlayer)
    {
        return 1f + Mathf.Max(0, _players - 1) * _perExtraPlayer;
    }

    /// <summary>인원별 표(1명, 2명, …)에서 배율을 고른다. 표보다 많은 인원은 마지막 값, 빈 표면 1.</summary>
    public static float Pick(IReadOnlyList<float> _byPlayers, int _players)
    {
        return _byPlayers == null || _byPlayers.Count == 0 ? 1f : _byPlayers[Mathf.Clamp(_players, 1, _byPlayers.Count) - 1];
    }

    /// <summary>강화로 늘어난 속도에만 인원 배율을 곱한다. 처음 속도(_base)는 몇 명이든 그대로다.</summary>
    public static float ScaleUpgraded(float _total, float _base, float _multiplier)
    {
        float _kept = Mathf.Min(_total, _base);
        return _kept + (_total - _kept) * _multiplier;
    }

    /// <summary>피해를 인원 배율로 나눠 반올림한다. 아무리 줄어도 1은 준다.</summary>
    public static int ScaleDamage(int _damage, int _players, float _hpPerExtraPlayer)
    {
        return Mathf.Max(1, Mathf.RoundToInt(_damage / Multiplier(_players, _hpPerExtraPlayer)));
    }
}
