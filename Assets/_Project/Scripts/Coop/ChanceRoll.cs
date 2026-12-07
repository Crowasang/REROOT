using UnityEngine;

// 확률 판정(두 번 치기·행운 수확·스킬). roll(0~1)이 확률보다 작으면 맞음. 순수 계산.
public static class ChanceRoll
{
    /// <summary>확률(0~1, 범위 밖은 잘라냄)에 roll이 들어가면 true.</summary>
    public static bool Hit(float _chance, float _roll)
    {
        return _chance > 0f && _roll < Mathf.Clamp01(_chance);
    }

    /// <summary>맞으면 두 배, 아니면 그대로.</summary>
    public static int DoubleIf(int _amount, float _chance, float _roll)
    {
        return Hit(_chance, _roll) ? _amount * 2 : _amount;
    }
}
