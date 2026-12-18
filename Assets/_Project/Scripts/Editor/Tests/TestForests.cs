using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// 테스트용 작은 숲(2,000그루, 가운데 14m 비움, 기본은 거리 배율 없음). 만든 에셋은 created에 담아 테스트가 끝나면 지운다.
public static class TestForests
{
    public const int TREE_COUNT = 2_000;

    public static Forest Create(int _maxHp, List<Object> _created, out StageData _stage, int _seed = 77, float _hardnessPerDistance = 0f, RelicSettings _relics = null)
    {
        TreeData _tree = ScriptableObject.CreateInstance<TreeData>();
        var _treeSerialized = new SerializedObject(_tree);
        _treeSerialized.FindProperty("_maxHp").intValue = _maxHp;
        _treeSerialized.FindProperty("_reward").intValue = 10;
        _treeSerialized.ApplyModifiedPropertiesWithoutUndo();

        _stage = ScriptableObject.CreateInstance<StageData>();
        var _stageSerialized = new SerializedObject(_stage);
        _stageSerialized.FindProperty("_primaryTree").objectReferenceValue = _tree;
        _stageSerialized.ApplyModifiedPropertiesWithoutUndo();

        CoopSettings _settings = ScriptableObject.CreateInstance<CoopSettings>();
        var _settingsSerialized = new SerializedObject(_settings);
        // 목표에는 세계수 1그루가 들어가므로 숲은 TREE_COUNT그루
        _settingsSerialized.FindProperty("_treeGoal").intValue = TREE_COUNT + 1;
        // 기본은 거리 배율 없음(체력 = 나무 체력 그대로). 단단함을 보는 테스트만 켠다.
        _settingsSerialized.FindProperty("_treeHardnessPerDistance").floatValue = _hardnessPerDistance;
        _settingsSerialized.ApplyModifiedPropertiesWithoutUndo();

        _created.Add(_tree);
        _created.Add(_stage);
        _created.Add(_settings);

        var _forest = new Forest(_settings, _relics);
        _forest.Spawn(_stage, _seed);
        return _forest;
    }

    /// <summary>(x, 0, 0) 근처 서 있는 나무 번호들. 가운데 비움 밖이라 늘 나무가 있다.</summary>
    public static List<int> StandingNear(Forest _forest, float _x = 20f, float _radius = 5f)
    {
        var _results = new List<int>();
        _forest.QueryStanding(new Vector3(_x, 0f, 0f), _radius, _results);
        return _results;
    }
}
