using UnityEngine;

// Splinter: 휘두르기로 나무를 쓰러뜨리면 그 피해의 일부를 주변 나무에도 준다. 순수 계산.
public static class Splinter
{
    /// <summary>주변 나무가 받는 피해 = 쓰러뜨린 피해 × 비율(반올림, 최소 1). 비율이 0 이하면 0.</summary>
    public static int Damage(int _hitDamage, float _ratio)
    {
        return _ratio <= 0f ? 0 : Mathf.Max(1, Mathf.RoundToInt(_hitDamage * _ratio));
    }
}
