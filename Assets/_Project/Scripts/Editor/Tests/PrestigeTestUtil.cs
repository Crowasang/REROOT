using UnityEditor;
using UnityEngine;

// 환생 테스트에서 쓰는 설정 생성 도우미
internal static class PrestigeTestUtil
{
    // requiredUnlocks: 환생 횟수별로 사야 환생할 수 있는 해금 강화(0회 → 첫 번째, 1회 → 두 번째 …, 넘치면 마지막). 비우면 조건 없음.
    public static PrestigeSettings CreateSettings(int _baseWood = 100, float _growth = 1.5f, int _max = 4, int _seeds = 1, params UpgradeData[] _requiredUnlocks)
    {
        PrestigeSettings _settings = ScriptableObject.CreateInstance<PrestigeSettings>();
        SerializedObject _serialized = new(_settings);
        _serialized.FindProperty("_baseRequiredWood").intValue = _baseWood;
        _serialized.FindProperty("_requiredGrowth").floatValue = _growth;
        _serialized.FindProperty("_maxPrestiges").intValue = _max;
        _serialized.FindProperty("_seedsPerPrestige").intValue = _seeds;
        SerializedProperty _list = _serialized.FindProperty("_requiredUnlocks");
        _list.arraySize = _requiredUnlocks.Length;
        for (int _i = 0; _i < _requiredUnlocks.Length; _i++)
        {
            _list.GetArrayElementAtIndex(_i).objectReferenceValue = _requiredUnlocks[_i];
        }

        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _settings;
    }

    // 환생 한 번마다 더 주는 씨앗과, 환생 한 번마다 늘어나는 공격력 배율
    public static void SetGrowth(PrestigeSettings _settings, int _extraSeeds, float _damageBonus)
    {
        SerializedObject _serialized = new(_settings);
        _serialized.FindProperty("_extraSeedsPerPrestige").intValue = _extraSeeds;
        _serialized.FindProperty("_damageBonusPerPrestige").floatValue = _damageBonus;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
