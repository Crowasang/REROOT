using UnityEngine;

// 나무 단단함(순수). 숲 가운데서 멀수록 체력과 보상에 배율을 곱한다(체력은 거리대로, 보상은 깔끔한 수가 나오게 단계로).
// 보상 배율 = 1 + x × 기준 거리마다 늘어나는 양(x = 거리 / 기준 거리). 체력은 여기에 x² 몫을 더해 멀수록 조금씩 더 단단해진다. 공격력 강화가 한 방에서 끝나지 않고 먼 숲으로 갈 이유가 된다.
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

    /// <summary>체력용 배율. 보상 배율(Multiplier)에 거리 제곱 몫을 더한다.</summary>
    public static float HealthMultiplier(float _distance, float _distancePerStep, float _growthPerStep, float _squaredGrowth)
    {
        float _multiplier = Multiplier(_distance, _distancePerStep, _growthPerStep);
        if (_distancePerStep <= 0f || _squaredGrowth <= 0f)
        {
            return _multiplier;
        }

        float _steps = Mathf.Max(0f, _distance) / _distancePerStep;
        return _multiplier + _steps * _steps * _squaredGrowth;
    }

    /// <summary>보상용 배율. 거리를 가장 가까운 기준 거리 단계로 맞춰, 가운데 근처는 딱 1배이고 멀리 가면 계단처럼 오른다(평균은 Multiplier와 같다).</summary>
    public static float SteppedMultiplier(float _distance, float _distancePerStep, float _growthPerStep)
    {
        if (_distancePerStep <= 0f)
        {
            return 1f;
        }

        float _step = Mathf.Floor(Mathf.Max(0f, _distance) / _distancePerStep + 0.5f);
        return Multiplier(_step * _distancePerStep, _distancePerStep, _growthPerStep);
    }

    /// <summary>값 × 배율을 반올림한다(최소 1).</summary>
    public static int Scale(int _baseValue, float _multiplier)
    {
        return Mathf.Max(1, Mathf.RoundToInt(_baseValue * _multiplier));
    }
}
