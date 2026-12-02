using UnityEngine;

// 치명타 계산. 오브젝트를 만들지 않는 순수 계산이라 주사위 값(roll)을 밖에서 넣어 시험할 수 있다.
public static class CriticalHit
{
    /// <summary>roll(0~1)이 chance보다 작으면 치명타.</summary>
    public static bool IsCritical(float _chance, float _roll)
    {
        return _roll < _chance;
    }

    /// <summary>치명타면 피해에 배율을 곱한다(반올림, 최소 1). 아니면 그대로.</summary>
    public static int Apply(int _damage, float _chance, float _multiplier, float _roll)
    {
        return IsCritical(_chance, _roll) ? Mathf.Max(1, Mathf.RoundToInt(_damage * _multiplier)) : _damage;
    }
}
