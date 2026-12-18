using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 유물 나무 자리: 숲 시드와 설정만으로 정해지고, 서로 다르고, 목표 거리 근처의 실제 나무 자리다.
public class RelicLayoutTests
{
    private const float SPACING = 2.5f;
    private readonly List<Object> _created = new();
    private ForestGrid _grid;

    [SetUp]
    public void SetUp()
    {
        // 반지름 약 170m 숲
        _grid = new ForestGrid(20_000, SPACING, 8, 14f, Vector2.zero);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (Object _object in _created)
        {
            Object.DestroyImmediate(_object);
        }

        _created.Clear();
    }

    private RelicSettings Make(params (float distance, int seeds)[] _entries)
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
        }

        _serialized.ApplyModifiedPropertiesWithoutUndo();
        _created.Add(_settings);
        return _settings;
    }

    [Test]
    public void Compute_SameSeed_SameSlots()
    {
        RelicSettings _settings = Make((30f, 1), (80f, 2), (150f, 3));

        CollectionAssert.AreEqual(RelicLayout.Compute(_grid, 7, _settings), RelicLayout.Compute(_grid, 7, _settings));
    }

    [Test]
    public void Compute_SlotsAreDistinctAndExist()
    {
        // 같은 거리를 여러 번 넣어도 서로 다른 자리다.
        RelicSettings _settings = Make((30f, 1), (30f, 1), (30f, 1), (80f, 2), (150f, 3));
        int[] _slots = RelicLayout.Compute(_grid, 11, _settings);

        Assert.AreEqual(5, _slots.Length);
        CollectionAssert.AllItemsAreUnique(_slots);
        foreach (int _slot in _slots)
        {
            Assert.IsTrue(_grid.Exists(_slot), "없는 자리 " + _slot);
        }
    }

    [Test]
    public void Compute_SlotsNearTargetDistance()
    {
        float[] _distances = { 30f, 80f, 150f };
        RelicSettings _settings = Make((_distances[0], 1), (_distances[1], 2), (_distances[2], 3));
        int[] _slots = RelicLayout.Compute(_grid, 3, _settings);

        for (int i = 0; i < _slots.Length; i++)
        {
            float _actual = _grid.CellCenter(_slots[i]).magnitude;
            Assert.AreEqual(_distances[i], _actual, SPACING * 2f, "유물 " + i);
        }
    }

    [Test]
    public void Compute_DifferentSeed_DifferentSlots()
    {
        RelicSettings _settings = Make((80f, 1), (150f, 2));

        CollectionAssert.AreNotEqual(RelicLayout.Compute(_grid, 1, _settings), RelicLayout.Compute(_grid, 2, _settings));
    }

    [Test]
    public void Compute_NullOrEmptySettings_ReturnsEmpty()
    {
        Assert.AreEqual(0, RelicLayout.Compute(_grid, 1, null).Length);
        Assert.AreEqual(0, RelicLayout.Compute(_grid, 1, Make()).Length);
    }

    [Test]
    public void DefaultAsset_SeedsMatchSeedUpgradeCosts()
    {
        var _relics = AssetDatabase.LoadAssetAtPath<RelicSettings>("Assets/_Project/Data/Coop/RelicSettings_01_Default.asset");
        var _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>("Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset");
        Assert.IsNotNull(_relics, "RelicSettings_01_Default 없음");
        Assert.IsNotNull(_catalog, "UpgradeCatalog_02_Coop 없음");

        long _seedCosts = 0;
        foreach (UpgradeData _upgrade in _catalog.Upgrades)
        {
            if (_upgrade == null || _upgrade.Currency != UpgradeCurrency.Seed)
            {
                continue;
            }

            for (int _level = 0; _level < _upgrade.MaxLevel; _level++)
            {
                _seedCosts += _upgrade.GetCost(_level);
            }
        }

        Assert.AreEqual(_seedCosts, _relics.TotalSeeds, "유물 씨앗 합이 씨앗 강화 비용 합과 달라요");
    }
}
