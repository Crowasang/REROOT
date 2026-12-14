using UnityEditor;
using UnityEngine;

// 테스트용 정화 설정: 셰이더만 넣은 PurifySettings를 만든다.
internal static class PurifyTestSettings
{
    public static PurifySettings Create(Shader _shader)
    {
        PurifySettings _settings = ScriptableObject.CreateInstance<PurifySettings>();
        SerializedObject _so = new(_settings);
        _so.FindProperty("_shader").objectReferenceValue = _shader;
        _so.ApplyModifiedPropertiesWithoutUndo();
        return _settings;
    }
}
