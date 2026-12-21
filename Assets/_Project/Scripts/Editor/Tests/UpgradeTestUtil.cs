using UnityEditor;
using UnityEngine;

// 강화 테스트에서 쓰는 데이터 생성 도우미. SO의 private 필드는 SerializedObject로 채운다.
internal static class UpgradeTestUtil
{
    public static UpgradeData CreateUpgrade(string _id, int _maxLevel = 10, int _baseCost = 10, params UpgradeData[] _prerequisites)
    {
        UpgradeData _upgrade = ScriptableObject.CreateInstance<UpgradeData>();
        SerializedObject _serialized = new(_upgrade);
        _serialized.FindProperty("_id").stringValue = _id;
        _serialized.FindProperty("_maxLevel").intValue = _maxLevel;
        _serialized.FindProperty("_baseCost").intValue = _baseCost;
        _serialized.FindProperty("_costGrowth").floatValue = 1f;
        _serialized.FindProperty("_category").enumValueIndex = (int)UpgradeCategory.Axe;

        _serialized.ApplyModifiedPropertiesWithoutUndo();
        SetPrerequisites(_upgrade, _prerequisites);
        return _upgrade;
    }

    public static void SetRequiresMaxedPrerequisites(UpgradeData _upgrade, bool _value)
    {
        SerializedObject _serialized = new(_upgrade);
        _serialized.FindProperty("_requiresMaxedPrerequisites").boolValue = _value;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void SetCurrency(UpgradeData _upgrade, UpgradeCurrency _currency)
    {
        SerializedObject _serialized = new(_upgrade);
        _serialized.FindProperty("_currency").enumValueIndex = (int)_currency;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void SetCategory(UpgradeData _upgrade, UpgradeCategory _category)
    {
        SerializedObject _serialized = new(_upgrade);
        _serialized.FindProperty("_category").enumValueIndex = (int)_category;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // 환생을 이만큼 해야 살 수 있게 한다(4·6·8스테이지 해금).
    public static void SetRequiredRelics(UpgradeData _upgrade, int _count)
    {
        SerializedObject _serialized = new(_upgrade);
        _serialized.FindProperty("_requiredRelics").intValue = _count;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    // 단계마다 stat에 flat만큼 더하는 효과 하나를 넣는다(startLevel 단계부터 적용).
    public static void SetFlatEffect(UpgradeData _upgrade, StatType _stat, float _valuePerLevel, int _startLevel = 1)
    {
        SerializedObject _serialized = new(_upgrade);
        SerializedProperty _effects = _serialized.FindProperty("_effects");
        _effects.arraySize = 1;
        SerializedProperty _effect = _effects.GetArrayElementAtIndex(0);
        _effect.FindPropertyRelative("_stat").intValue = (int)_stat;
        _effect.FindPropertyRelative("_modifierType").intValue = (int)StatModifierType.Flat;
        _effect.FindPropertyRelative("_valuePerLevel").floatValue = _valuePerLevel;
        _effect.FindPropertyRelative("_startLevel").intValue = _startLevel;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void SetPrerequisites(UpgradeData _upgrade, params UpgradeData[] _prerequisites)
    {
        SerializedObject _serialized = new(_upgrade);
        SerializedProperty _list = _serialized.FindProperty("_prerequisites");
        _list.arraySize = _prerequisites.Length;
        for (int _i = 0; _i < _prerequisites.Length; _i++)
        {
            _list.GetArrayElementAtIndex(_i).objectReferenceValue = _prerequisites[_i];
        }

        _serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    public static UpgradeCatalog CreateCatalog(UpgradeData _ending, params UpgradeData[] _upgrades)
    {
        UpgradeCatalog _catalog = ScriptableObject.CreateInstance<UpgradeCatalog>();
        SerializedObject _serialized = new(_catalog);

        SerializedProperty _list = _serialized.FindProperty("_upgrades");
        _list.arraySize = _upgrades.Length;
        for (int _i = 0; _i < _upgrades.Length; _i++)
        {
            _list.GetArrayElementAtIndex(_i).objectReferenceValue = _upgrades[_i];
        }

        SerializedProperty _endingProperty = _serialized.FindProperty("_endingUpgrade");
        if (_endingProperty != null)
        {
            _endingProperty.objectReferenceValue = _ending;
        }

        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _catalog;
    }

    // 세이브에서 불러온 것처럼 레벨을 넣는다(선행 조건과 무관하게).
    public static void SetLevel(UpgradeService _service, UpgradeData _upgrade, int _level)
    {
        SaveData _data = new();
        _service.Write(_data);
        _data.UpgradeLevels[_upgrade.Id] = _level;
        _service.Load(_data);
    }
}
