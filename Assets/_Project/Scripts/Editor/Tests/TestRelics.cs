using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// 테스트용 유물 설정. 만든 에셋은 created에 담아 테스트가 끝나면 지운다.
public static class TestRelics
{
    public static RelicSettings Make(List<Object> _created, int _hpMultiplier, params (float distance, int seeds)[] _entries)
    {
        RelicSettings _settings = ScriptableObject.CreateInstance<RelicSettings>();
        var _serialized = new SerializedObject(_settings);
        SerializedProperty _relics = _serialized.FindProperty("_relics");
        _relics.arraySize = _entries.Length;
        for (int i = 0; i < _entries.Length; i++)
        {
            SerializedProperty _element = _relics.GetArrayElementAtIndex(i);
            _element.FindPropertyRelative("_distance").floatValue = _entries[i].distance;
            _element.FindPropertyRelative("_seeds").intValue = _entries[i].seeds;
            _element.FindPropertyRelative("_hpMultiplier").intValue = _hpMultiplier;
        }

        _serialized.ApplyModifiedPropertiesWithoutUndo();
        _created.Add(_settings);
        return _settings;
    }
}
