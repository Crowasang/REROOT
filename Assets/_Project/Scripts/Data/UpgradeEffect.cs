using System;
using UnityEngine;

// 강화 한 단계마다 어떤 수치를 얼마나 바꾸는지. 강화 하나가 여러 효과를 가질 수 있다.
[Serializable]
public struct UpgradeEffect
{
    [SerializeField] private StatType _stat;
    [SerializeField] private StatModifierType _modifierType;
    [Tooltip("한 단계당 값. Flat이면 더하는 양, Percent면 비율(0.1 = +10%).")]
    [SerializeField] private float _valuePerLevel;
    [Tooltip("이 단계부터 효과가 붙는다. 2면 1단계에는 없고 2단계부터 한 단계당 값만큼. 0이나 1이면 1단계부터.")]
    [SerializeField, Min(0)] private int _startLevel;

    public StatType Stat => _stat;
    public StatModifierType ModifierType => _modifierType;
    public float ValuePerLevel => _valuePerLevel;

    /// <summary>강화 레벨이 level일 때 효과가 붙는 단계 수. 시작 단계 전이면 0.</summary>
    public int ActiveLevels(int _level)
    {
        return Mathf.Max(0, _level - Mathf.Max(1, _startLevel) + 1);
    }
}
