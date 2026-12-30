using System;
using System.Collections.Generic;
using R3;
using NUnit.Framework;

// UpgradeService의 열림 판정(선행 강화)과 구매 제한
public class UpgradeServiceTests
{
    private Wallet _wallet;

    [SetUp]
    public void SetUp()
    {
        _wallet = new Wallet();
        _wallet.AddWood(1000);
    }

    [TearDown]
    public void TearDown()
    {
        _wallet.Dispose();
    }

    [Test]
    public void IsUnlocked_NoPrerequisites_True()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeService _service = CreateService(_root);

        Assert.IsTrue(_service.IsUnlocked(_root));
    }

    [Test]
    public void IsUnlocked_PrerequisiteNotBought_False()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeData _child = UpgradeTestUtil.CreateUpgrade("child", 10, 10, _root);
        UpgradeService _service = CreateService(_root, _child);

        Assert.IsFalse(_service.IsUnlocked(_child));
    }

    [Test]
    public void IsUnlocked_OneOfTwoBought_False()
    {
        UpgradeData _a = UpgradeTestUtil.CreateUpgrade("a");
        UpgradeData _b = UpgradeTestUtil.CreateUpgrade("b");
        UpgradeData _merge = UpgradeTestUtil.CreateUpgrade("merge", 1, 10, _a, _b);
        UpgradeService _service = CreateService(_a, _b, _merge);

        Assert.IsTrue(_service.TryPurchase(_a));

        Assert.IsFalse(_service.IsUnlocked(_merge));
    }

    [Test]
    public void IsUnlocked_AllBought_True()
    {
        UpgradeData _a = UpgradeTestUtil.CreateUpgrade("a");
        UpgradeData _b = UpgradeTestUtil.CreateUpgrade("b");
        UpgradeData _merge = UpgradeTestUtil.CreateUpgrade("merge", 1, 10, _a, _b);
        UpgradeService _service = CreateService(_a, _b, _merge);

        Assert.IsTrue(_service.TryPurchase(_a));
        Assert.IsTrue(_service.TryPurchase(_b));

        Assert.IsTrue(_service.IsUnlocked(_merge));
    }

    [Test]
    public void CanPurchase_LockedWithEnoughWood_False()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeData _child = UpgradeTestUtil.CreateUpgrade("child", 10, 10, _root);
        UpgradeService _service = CreateService(_root, _child);

        Assert.IsFalse(_service.CanPurchase(_child));
    }

    [Test]
    public void TryPurchase_Locked_DoesNotSpendWood()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeData _child = UpgradeTestUtil.CreateUpgrade("child", 10, 10, _root);
        UpgradeService _service = CreateService(_root, _child);

        Assert.IsFalse(_service.TryPurchase(_child));
        Assert.AreEqual(1000, _wallet.Wood.CurrentValue);
        Assert.AreEqual(0, _service.GetLevel(_child));
    }

    [Test]
    public void SeedUpgrade_PaidWithSeedsNotWood()
    {
        UpgradeData _roots = UpgradeTestUtil.CreateUpgrade("roots", 1, 1);
        UpgradeTestUtil.SetCurrency(_roots, UpgradeCurrency.Seed);
        UpgradeService _service = CreateService(_roots);

        Assert.IsFalse(_service.CanPurchase(_roots), "씨앗이 없으면 목재가 많아도 못 산다");

        _wallet.AddSeeds(1);
        Assert.IsTrue(_service.TryPurchase(_roots));
        Assert.AreEqual(0, _wallet.Seeds.CurrentValue);
        Assert.AreEqual(1000, _wallet.Wood.CurrentValue);
    }

    [Test]
    public void ResetRunUpgrades_ClearsWoodUpgradesOnly()
    {
        UpgradeData _axe = UpgradeTestUtil.CreateUpgrade("axe", 10, 10);
        UpgradeData _roots = UpgradeTestUtil.CreateUpgrade("roots", 1, 1);
        UpgradeTestUtil.SetCurrency(_roots, UpgradeCurrency.Seed);
        UpgradeService _service = CreateService(_axe, _roots);
        _wallet.AddSeeds(1);
        _service.TryPurchase(_axe);
        _service.TryPurchase(_roots);
        int _changed = 0;
        using var _ = R3.ObservableSubscribeExtensions.Subscribe(_service.OnLevelChanged, _upgrade => _changed++);

        _service.ResetRunUpgrades();

        Assert.AreEqual(0, _service.GetLevel(_axe));
        Assert.AreEqual(1, _service.GetLevel(_roots));
        Assert.Greater(_changed, 0, "초기화를 알려야 화면·스테이지가 다시 그려진다");
    }

    private UpgradeService CreateService(params UpgradeData[] _upgrades)
    {
        return new UpgradeService(UpgradeTestUtil.CreateCatalog(null, _upgrades), _wallet);
    }

    // 첫 강화 튜토리얼: 1단계만 싸고 2단계부터는 원래 가격이다.
    [Test]
    public void GetCost_FirstLevelCost_OnlyChangesFirstLevel()
    {
        UpgradeData _upgrade = UpgradeTestUtil.CreateUpgrade("first", 3, 196);
        UnityEditor.SerializedObject _serialized = new(_upgrade);
        _serialized.FindProperty("_costGrowth").floatValue = 1.5f;
        _serialized.FindProperty("_firstLevelCost").intValue = 100;
        _serialized.ApplyModifiedPropertiesWithoutUndo();

        Assert.AreEqual(100, _upgrade.GetCost(0));
        Assert.AreEqual(294, _upgrade.GetCost(1));
        Assert.AreEqual(441, _upgrade.GetCost(2));
    }

    [Test]
    public void GetCost_PastIntMax_DoesNotOverflow()
    {
        UpgradeData _upgrade = UpgradeTestUtil.CreateUpgrade("big", 3, 2_000_000_000);
        UnityEditor.SerializedObject _serialized = new(_upgrade);
        _serialized.FindProperty("_costGrowth").floatValue = 1.5f;
        _serialized.ApplyModifiedPropertiesWithoutUndo();

        Assert.AreEqual(3_000_000_000L, _upgrade.GetCost(1));
    }

    [Test]
    public void TryPurchase_BalancePastIntMax_Buys()
    {
        UpgradeData _upgrade = UpgradeTestUtil.CreateUpgrade("big", 3, 2_000_000_000);
        _wallet.AddWood(3_000_000_000L);
        UpgradeService _service = CreateService(_upgrade);

        Assert.IsTrue(_service.TryPurchase(_upgrade));
        Assert.AreEqual(1_000_001_000L, _wallet.Wood.CurrentValue);
    }

    // 마지막 강화(정화의 물결)는 선행 강화를 끝까지 다 사야 열린다.
    [Test]
    public void IsUnlocked_MaxedPrerequisitesRequired_PartlyBought_False()
    {
        UpgradeData _a = UpgradeTestUtil.CreateUpgrade("a", 2, 10);
        UpgradeData _last = UpgradeTestUtil.CreateUpgrade("last", 1, 10, _a);
        UpgradeTestUtil.SetRequiresMaxedPrerequisites(_last, true);
        UpgradeService _service = CreateService(_a, _last);

        Assert.IsTrue(_service.TryPurchase(_a));

        Assert.IsFalse(_service.IsUnlocked(_last));
    }

    [Test]
    public void IsUnlocked_MaxedPrerequisitesRequired_AllMaxed_True()
    {
        UpgradeData _a = UpgradeTestUtil.CreateUpgrade("a", 2, 10);
        UpgradeData _last = UpgradeTestUtil.CreateUpgrade("last", 1, 10, _a);
        UpgradeTestUtil.SetRequiresMaxedPrerequisites(_last, true);
        UpgradeService _service = CreateService(_a, _last);

        Assert.IsTrue(_service.TryPurchase(_a));
        Assert.IsTrue(_service.TryPurchase(_a));

        Assert.IsTrue(_service.IsUnlocked(_last));
    }

    // 참가자 화면은 누가 하나 살 때마다 전체 레벨을 다시 불러온다. 바뀐 것만 알려야 스탯과 강화창을 한 번만 다시 계산한다.
    [Test]
    public void Load_NotifiesOnlyChangedUpgrades()
    {
        UpgradeData _a = UpgradeTestUtil.CreateUpgrade("a", 5);
        UpgradeData _b = UpgradeTestUtil.CreateUpgrade("b", 5);
        UpgradeData _c = UpgradeTestUtil.CreateUpgrade("c", 5);
        UpgradeService _service = CreateService(_a, _b, _c);
        _service.Load(Levels(("a", 1), ("c", 2)));
        List<UpgradeData> _changed = new();
        using IDisposable _subscription = _service.OnLevelChanged.Subscribe(_changed.Add);

        _service.Load(Levels(("a", 1), ("b", 1)));

        CollectionAssert.AreEqual(new[] { _b, _c }, _changed);
        Assert.AreEqual(0, _service.GetLevel(_c));
    }

    private static SaveData Levels(params (string Id, int Level)[] _levels)
    {
        SaveData _data = new();
        foreach ((string _id, int _level) in _levels)
        {
            _data.UpgradeLevels[_id] = _level;
        }

        return _data;
    }
}
