using UnityEngine;

// 나무 단단함(순수). 숲 가운데서 멀수록 체력과 보상에 같은 배율을 곱한다.
// 배율 = 1 + 거리 / 기준 거리 × 기준 거리마다 늘어나는 양. 공격력 강화가 한 방에서 끝나지 않고 먼 숲으로 갈 이유가 된다.
public static class TreeHardness
{
    public static float Multiplier(float _distance, float _distancePerStep, float _growthPerStep)
    {
        if (_distancePerStep <= 0f || _growthPerStep <= 0f)
        {
            return 1f;
        }

        return 1f + Mathf.Max(0f, _distance) / _distancePerStep * _growthPerStep;
    }

    /// <summary>값 × 배율을 반올림한다(최소 1).</summary>
    public static int Scale(int _baseValue, float _multiplier)
    {
        return Mathf.Max(1, Mathf.RoundToInt(_baseValue * _multiplier));
    }
}
