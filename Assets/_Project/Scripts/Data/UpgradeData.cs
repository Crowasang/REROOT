using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

// 강화 하나의 정의. 새 강화는 이 에셋을 하나 만들어 UpgradeCatalog에 넣으면 끝난다.
[CreateAssetMenu(fileName = "Upgrade", menuName = "REROOT/Upgrade Data")]
public class UpgradeData : ScriptableObject
{
    [Tooltip("저장 파일에 쓰는 고유 키. 출시 후에는 바꾸지 않는다.")]
    [SerializeField] private string _id;
    [SerializeField] private string _displayName;
    [SerializeField, TextArea] private string _description;
    [SerializeField] private Sprite _icon;
    [Tooltip("Tab 강화창의 탭(목재 강화만). 씨앗 강화는 None.")]
    [SerializeField] private UpgradeCategory _category;

    [Header("단계와 비용")]
    [Tooltip("사는 재화. Wood는 골드로 사는 일반 강화, Seed는 씨앗으로 사는 영구 강화.")]
    [SerializeField] private UpgradeCurrency _currency = UpgradeCurrency.Wood;
    [SerializeField, Min(1)] private int _maxLevel = 10;
    [Tooltip("1단계를 살 때의 비용")]
    [SerializeField, Min(0)] private int _baseCost = 20;
    [Tooltip("단계가 오를 때마다 비용에 곱하는 값")]
    [SerializeField, Min(1f)] private float _costGrowth = 1.5f;
    [Tooltip("1단계만 이 가격으로 판다(첫 강화 튜토리얼용). 0이면 끔. 2단계부터는 원래 비용 그대로다.")]
    [SerializeField, Min(0)] private int _firstLevelCost;

    [Header("효과")]
    [SerializeField] private UpgradeEffect[] _effects;

    [Header("스킬트리")]
    [Tooltip("이 강화가 열리려면 모두 1레벨 이상 사야 하는 강화. 비어 있으면 처음부터 열려 있다.")]
    [SerializeField] private UpgradeData[] _prerequisites;
    [Tooltip("켜면 선행 강화를 1레벨이 아니라 끝까지(최대 레벨) 다 사야 열린다(마지막 강화 정화의 물결: 다른 골드 강화를 다 산 뒤에 엔딩으로).")]
    [SerializeField] private bool _requiresMaxedPrerequisites;
    [Tooltip("유물 나무를 이만큼 찾아야 살 수 있다(씨앗 강화). 0이면 조건 없음.")]
    [SerializeField, Min(0), FormerlySerializedAs("_requiredPrestiges")] private int _requiredRelics;

    public string Id => _id;
    public string DisplayName => _displayName;
    public string Description => _description;
    public Sprite Icon => _icon;
    public UpgradeCategory Category => _category;
    public UpgradeCurrency Currency => _currency;
    public int MaxLevel => _maxLevel;
    public IReadOnlyList<UpgradeEffect> Effects => _effects;
    public IReadOnlyList<UpgradeData> Prerequisites => _prerequisites ?? System.Array.Empty<UpgradeData>();
    public int RequiredRelics => _requiredRelics;
    public bool RequiresMaxedPrerequisites => _requiresMaxedPrerequisites;

    /// <summary>선행 강화 하나가 이 레벨 이상이어야 이 강화가 열린다(보통 1, 끝까지 사야 하면 그 강화의 최대 레벨).</summary>
    public int RequiredLevelOf(UpgradeData _prerequisite)
    {
        return _requiresMaxedPrerequisites ? _prerequisite.MaxLevel : 1;
    }

    // currentLevel에서 다음 단계로 올리는 비용
    public long GetCost(int _currentLevel)
    {
        if (_currentLevel == 0 && _firstLevelCost > 0)
        {
            return _firstLevelCost;
        }

        return (long)Math.Round(_baseCost * Math.Pow(_costGrowth, _currentLevel));
    }
}
