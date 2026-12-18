using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 숲이 유물 나무를 안다: 자리, 체력 배율, 씨앗, 시드가 바뀌면 다시 계산, 일꾼은 유물을 건너뛴다.
public class ForestRelicTests
{
    private const int HP = 2;
    private const int MULTIPLIER = 5;
    private readonly List<Object> _created = new();
    private Forest _forest;
    private StageData _stage;
    private RelicSettings _relics;

    [SetUp]
    public void SetUp()
    {
        _relics = TestRelics.Make(_created, MULTIPLIER, (20f, 3), (40f, 5));
        _forest = TestForests.Create(HP, _created, out _stage, 77, 0f, _relics);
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

    private int NonRelicSlot()
    {
        foreach (int _index in TestForests.StandingNear(_forest))
        {
            if (!_forest.IsRelic(_index))
            {
                return _index;
            }
        }

        Assert.Fail("보통 나무가 없어요");
        return -1;
    }

    [Test]
    public void RelicSlots_MatchLayout_AndIsRelic()
    {
        CollectionAssert.AreEqual(RelicLayout.Compute(_forest.Grid, 77, _relics), _forest.RelicSlots);
        Assert.IsTrue(_forest.IsRelic(_forest.RelicSlots[0]));
        Assert.IsFalse(_forest.IsRelic(NonRelicSlot()));
    }

    [Test]
    public void Relic_HasMultipliedHp()
    {
        int _relic = _forest.RelicSlots[0];
        Assert.AreEqual(HP * MULTIPLIER, _forest.MaxHpOf(_relic));

        Assert.IsFalse(_forest.Hit(_relic, HP, false).IsFelled, "보통 체력만큼 쳐도 쓰러지면 안 돼요");
        Assert.IsTrue(_forest.Hit(_relic, HP * MULTIPLIER, false).IsFelled);
    }

    // 유물 자리에는 다른 나무가 서지만, 보상은 그 자리 숲 나무 그대로고, 체력은 자리와 상관없이 유물 나무가 정한다.
    [Test]
    public void Relic_UsesRelicTreeHp_ButForestReward()
    {
        TreeData _tree = ScriptableObject.CreateInstance<TreeData>();
        _created.Add(_tree);
        UnityEditor.SerializedObject _treeSerialized = new(_tree);
        _treeSerialized.FindProperty("_maxHp").intValue = HP * 3;
        _treeSerialized.ApplyModifiedPropertiesWithoutUndo();
        UnityEditor.SerializedObject _serialized = new(_relics);
        _serialized.FindProperty("_tree").objectReferenceValue = _tree;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        TreePlacement _relic = _forest.PlacementOf(_forest.RelicSlots[0]);
        TreePlacement _normal = _forest.PlacementOf(NonRelicSlot());

        Assert.IsTrue(_relic.IsRelic);
        Assert.AreSame(_tree, _forest.DataFor(_relic));
        Assert.AreSame(_stage.PrimaryTree, _forest.DataFor(_normal));
        Assert.AreEqual(HP * 3, _forest.MaxHpFor(_relic));
        Assert.AreEqual(HP * 3 * MULTIPLIER, _forest.MaxHpOf(_forest.RelicSlots[0]));
        Assert.AreEqual(HP, _forest.MaxHpFor(_normal));
        Assert.AreEqual(_forest.RewardFor(_normal), _forest.RewardFor(_relic));
    }

    // 먼 유물일수록 단단하다: 유물마다 자기 배수를 쓴다.
    [Test]
    public void Relic_UsesItsOwnMultiplier()
    {
        UnityEditor.SerializedObject _serialized = new(_relics);
        _serialized.FindProperty("_relics").GetArrayElementAtIndex(1).FindPropertyRelative("_hpMultiplier").intValue = 50;
        _serialized.ApplyModifiedPropertiesWithoutUndo();

        Assert.AreEqual(HP * MULTIPLIER, _forest.MaxHpOf(_forest.RelicSlots[0]));
        Assert.AreEqual(HP * 50, _forest.MaxHpOf(_forest.RelicSlots[1]));
    }

    [Test]
    public void NonRelic_MaxHpOf_EqualsMaxHpFor()
    {
        int _index = NonRelicSlot();
        Assert.AreEqual(_forest.MaxHpFor(_forest.PlacementOf(_index)), _forest.MaxHpOf(_index));
    }

    [Test]
    public void RelicSeedsOf_MatchesSettingsOrder_NonRelicZero()
    {
        Assert.AreEqual(3, _forest.RelicSeedsOf(_forest.RelicSlots[0]));
        Assert.AreEqual(5, _forest.RelicSeedsOf(_forest.RelicSlots[1]));
        Assert.AreEqual(0, _forest.RelicSeedsOf(NonRelicSlot()));
    }

    [Test]
    public void Restore_RecomputesRelicSlots()
    {
        _forest.Restore(_stage, 99, _forest.State.GetFelledBits(), null);

        CollectionAssert.AreEqual(RelicLayout.Compute(_forest.Grid, 99, _relics), _forest.RelicSlots);
    }

    [Test]
    public void NoRelicSettings_NoRelics()
    {
        Forest _plain = TestForests.Create(HP, _created, out _, 77);

        Assert.AreEqual(0, _plain.RelicSlots.Count);
        _plain.Dispose();
    }

    [Test]
    public void CrewTreeFinder_SkipsRelicTrees()
    {
        CrewSettings _crew = ScriptableObject.CreateInstance<CrewSettings>();
        _created.Add(_crew);
        var _finder = new CrewTreeFinder(_forest, new CrewRoster(), _crew);
        int _relic = _forest.RelicSlots[0];

        Assert.IsTrue(_finder.TryAssign(_forest.PlacementOf(_relic).Position, out int _picked));
        Assert.AreNotEqual(_relic, _picked);
        Assert.IsFalse(_forest.IsRelic(_picked));
    }
}
