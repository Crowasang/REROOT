using UnityEngine;

/// <summary>숲 정화 계산. 셰이더 `REROOT/Purify`의 식과 같다(테스트용 순수 계산).</summary>
public static class PurifyMath
{
    /// <summary>엔딩 뒤 숲 전체를 덮는 초록 원 반지름</summary>
    public const float FULL_RING = 100000f;

    /// <summary>벤 비율만큼 오르는 정화 정도(0~maxPurity)</summary>
    public static float Purity(long _felled, long _total, float _maxPurity)
    {
        if (_total <= 0) return 0f;
        return Mathf.Clamp01((float)((double)_felled / _total)) * _maxPurity;
    }

    /// <summary>숲 가운데에서 멀수록 짙어지는 오염 정도(near~1)</summary>
    public static float DistanceCorruption(float _distance, float _near, float _farDistance)
    {
        if (_farDistance <= 0f) return 1f;
        return Mathf.Lerp(_near, 1f, Mathf.Clamp01(_distance / _farDistance));
    }

    /// <summary>초록 원 안은 0, 바깥은 1. 원 가장자리 ringEdge(m) 동안 부드럽게 바뀐다.</summary>
    public static float RingFactor(float _distance, float _ringRadius, float _ringEdge)
    {
        if (_ringRadius <= 0f) return 1f;
        return Mathf.Clamp01((_distance - _ringRadius) / Mathf.Max(_ringEdge, 0.001f) + 1f);
    }

    /// <summary>한 지점의 최종 오염 정도(0 = 깨끗, 1 = 짙은 보라). strength는 재질별 세기(바닥은 더 진하게)</summary>
    public static float Corruption(float _distance, float _purity, float _ringRadius, float _ringEdge, float _near, float _farDistance, float _strength = 1f)
    {
        return Mathf.Clamp01(DistanceCorruption(_distance, _near, _farDistance) * (1f - _purity) * RingFactor(_distance, _ringRadius, _ringEdge) * _strength);
    }
}
