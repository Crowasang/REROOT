using UnityEngine;

// Splinter: 휘두르기로 나무를 쓰러뜨리면 주변 나무도 비율만큼의 확률로 같은 피해를 받는다. 순수 계산.
// 피해를 나눠 주면 나무가 흔들리기만 하고 서 있어 한 방에 안 베인 것처럼 보이므로, 걸린 나무만 통째로 친다.
public static class Splinter
{
    /// <summary>주변 나무 한 그루가 받는 피해. _roll(0~1)이 비율보다 작으면 휘두르기 피해를 그대로, 아니면 0. 비율이 1을 넘으면 늘 맞고 넘는 만큼 피해가 커진다.</summary>
    public static int Damage(int _hitDamage, float _ratio, float _roll)
    {
        if (_ratio <= 0f || (_ratio < 1f && _roll >= _ratio))
        {
            return 0;
        }

        return Mathf.Max(1, Mathf.RoundToInt(_hitDamage * Mathf.Max(1f, _ratio)));
    }
}
