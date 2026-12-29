using UnityEditor;
using UnityEngine;

// 스테이지 테스트에서 쓰는 데이터 생성 도우미. SO의 private 필드는 SerializedObject로 채운다.
internal static class StageTestUtil
{
    // unlockUpgrade가 null이면 처음부터 열린 스테이지
    public static StageData CreateStage(string _name, int _number, UpgradeData _unlockUpgrade = null)
    {
        StageData _stage = ScriptableObject.CreateInstance<StageData>();
        _stage.name = _name;
        SerializedObject _serialized = new(_stage);
        _serialized.FindProperty("_stageNumber").intValue = _number;
        _serialized.FindProperty("_stageName").stringValue = _name;
        _serialized.FindProperty("_unlockUpgrade").objectReferenceValue = _unlockUpgrade;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _stage;
    }
}
