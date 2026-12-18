using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 숲 가운데서 멀면 오염 나무가 서지만 체력·보상은 그 자리 숲 나무 그대로다. 유물 자리는 유물 나무가 먼저다.
public class ForestCorruptionTests
{
    private const int HP = 4;
    private const float START = 40f;
    private readonly List<Object> _created = new();
    private Forest _forest;
    private StageData _stage;
    private TreeData _corrupted;

    [SetUp]
    public void SetUp()
    {
        RelicSettings _relics = TestRelics.Make(_created, 5, (20f, 3), (50f, 5));
        _forest = TestForests.Create(HP, _created, out _stage, 77, 0f, _relics);
        _corrupted = ScriptableObject.CreateInstance<TreeData>();
        _created.Add(_corrupted);

        // 숲이 배치를 묻기 전이라 시작 거리 목록은 아직 만들어지지 않았다.
        var _serialized = new SerializedObject(_stage);
        SerializedProperty _list = _serialized.FindProperty("_corruptedTrees");
        _list.arraySize = 1;
        _list.GetArrayElementAtIndex(0).FindPropertyRelative("StartDistance").floatValue = START;
        _list.GetArrayElementAtIndex(0).FindPropertyRelative("Tree").objectReferenceValue = _corrupted;
        _serialized.FindProperty("_corruptedBlend").floatValue = 0f;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    [TearDown]
    public void TearDown()
    {
        _forest.Dispose();
        foreach (Object _object in _created)
        {
            Object.DestroyImmediate(_object);
        }

        _created.Clear();
    }

    [Test]
    public void FarTree_LooksCorrupted_NearTreeDoesNot()
    {
        foreach (int _index in TestForests.StandingNear(_forest, 20f))
        {
            if (!_forest.IsRelic(_index)) Assert.AreSame(_stage.PrimaryTree, _forest.DataOf(_index));
        }

        foreach (int _index in TestForests.StandingNear(_forest, START + 10f))
        {
            if (!_forest.IsRelic(_index)) Assert.AreSame(_corrupted, _forest.DataOf(_index));
        }
    }

    [Test]
    public void CorruptedTree_KeepsForestHpAndReward()
    {
        TreePlacement _far = _forest.PlacementOf(TestForests.StandingNear(_forest, START + 10f)[0]);

        Assert.AreEqual(HP, _forest.MaxHpFor(_far));
        Assert.AreEqual(_stage.PrimaryTree.Reward, _forest.RewardFor(_far));
    }

    [Test]
    public void RelicSlot_IsNotCorrupted()
    {
        TreePlacement _relic = _forest.PlacementOf(_forest.RelicSlots[1]);

        Assert.IsTrue(_relic.IsRelic);
        Assert.AreEqual(0, _relic.Corruption);
    }
}
