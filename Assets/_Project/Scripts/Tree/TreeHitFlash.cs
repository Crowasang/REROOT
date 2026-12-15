using UnityEngine;

// 나무가 맞았을 때 빨간 번쩍임 세기. 맞는 순간 가장 세고, 처음엔 빨리 빠지다 끝에서 천천히 사라진다.
public static class TreeHitFlash
{
    /// <summary>맞은 뒤 _elapsed초가 지났을 때 번쩍임 세기(0~1). 세기 × (1 - 지난 비율)².</summary>
    public static float Amount(float _elapsed, float _duration, float _strength)
    {
        if (_duration <= 0f)
        {
            return 0f;
        }

        float _remain = 1f - Mathf.Clamp01(_elapsed / _duration);
        return Mathf.Clamp01(_strength) * _remain * _remain;
    }
}
