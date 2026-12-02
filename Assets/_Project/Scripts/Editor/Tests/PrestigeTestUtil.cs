using UnityEditor;
using UnityEngine;

// 환생 테스트에서 쓰는 설정 생성 도우미
internal static class PrestigeTestUtil
{
    // requiredUnlock: 사야 환생할 수 있는 해금 강화(스테이지 3). null이면 조건 없음.
    public static PrestigeSettings CreateSettings(int _baseWood = 100, float _growth = 1.5f, int _max = 4, int _seeds = 1, UpgradeData _requiredUnlock = null)
    {
        PrestigeSettings _settings = ScriptableObject.CreateInstance<PrestigeSettings>();
        SerializedObject _serialized = new(_settings);
        _serialized.FindProperty("_baseRequiredWood").intValue = _baseWood;
        _serialized.FindProperty("_requiredGrowth").floatValue = _growth;
        _serialized.FindProperty("_maxPrestiges").intValue = _max;
        _serialized.FindProperty("_seedsPerPrestige").intValue = _seeds;
        _serialized.FindProperty("_requiredUnlock").objectReferenceValue = _requiredUnlock;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _settings;
    }
}
