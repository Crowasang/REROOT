using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 환생: 이번 회차에 번 목재를 세고, 조건을 채우면 목재·일반 강화를 초기화하고 씨앗을 준다.
public class PrestigeServiceTests
{
    private Wallet _wallet;
    private UpgradeData _axe;
    private UpgradeData _roots;
    private UpgradeService _upgrades;
    private PrestigeService _prestige;

    [SetUp]
    public void SetUp()
    {
        _wallet = new Wallet();
        _axe = UpgradeTestUtil.CreateUpgrade("axe", 10, 10);
        _roots = UpgradeTestUtil.CreateUpgrade("roots", 1, 1);
        UpgradeTestUtil.SetCurrency(_roots, UpgradeCurrency.Seed);
        _upgrades = new UpgradeService(UpgradeTestUtil.CreateCatalog(null, _axe, _roots), _wallet);
        _prestige = new PrestigeService(_wallet, _upgrades, CreateSettings(100, 1.5f, 2, 1));
    }

    [TearDown]
    public void TearDown()
    {
        _prestige.Dispose();
        _upgrades.Dispose();
        _wallet.Dispose();
    }

    private static PrestigeSettings CreateSettings(int _baseWood, float _growth, int _max, int _seeds)
    {
        PrestigeSettings _settings = ScriptableObject.CreateInstance<PrestigeSettings>();
        SerializedObject _serialized = new(_settings);
        _serialized.FindProperty("_baseRequiredWood").intValue = _baseWood;
        _serialized.FindProperty("_requiredGrowth").floatValue = _growth;
        _serialized.FindProperty("_maxPrestiges").intValue = _max;
        _serialized.FindProperty("_seedsPerPrestige").intValue = _seeds;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _settings;
    }

    [Test]
    public void RequiredUnlockNotBought_CannotPrestige()
    {
        UpgradeData _unlock = UpgradeTestUtil.CreateUpgrade("unlock_stage_3", 1, 10);
        UpgradeService _service = new(UpgradeTestUtil.CreateCatalog(null, _axe, _roots, _unlock), _wallet);
        PrestigeService _gated = new(_wallet, _service, PrestigeTestUtil.CreateSettings(100, 1.5f, 2, 1, _unlock));
        _wallet.AddWood(1000);

        Assert.IsFalse(_gated.IsStageReached);
        Assert.IsFalse(_gated.CanPrestige);

        Assert.IsTrue(_service.TryPurchase(_unlock));
        Assert.IsTrue(_gated.IsStageReached);
        Assert.IsTrue(_gated.CanPrestige);
        _gated.Dispose();
        _service.Dispose();
    }

    [Test]
    public void RunWood_CountsEarnedNotSpent()
    {
        _wallet.AddWood(60);
        _wallet.TrySpendWood(20);

        Assert.AreEqual(60, _prestige.RunWoodEarned.CurrentValue);
    }

    [Test]
    public void BelowRequirement_CannotPrestige()
    {
        _wallet.AddWood(99);

        Assert.IsFalse(_prestige.CanPrestige);
        Assert.IsFalse(_prestige.TryPrestige());
        Assert.AreEqual(0, _prestige.PrestigeCount.CurrentValue);
    }

    [Test]
    public void Prestige_ResetsRunKeepsRoots_GivesSeed()
    {
        _wallet.AddSeeds(1);
        _wallet.AddWood(120);
        _upgrades.TryPurchase(_axe);
        _upgrades.TryPurchase(_roots);

        Assert.IsTrue(_prestige.TryPrestige());

        Assert.AreEqual(0, _wallet.Wood.CurrentValue);
        Assert.AreEqual(0, _upgrades.GetLevel(_axe));
        Assert.AreEqual(1, _upgrades.GetLevel(_roots));
        Assert.AreEqual(1, _wallet.Seeds.CurrentValue);
        Assert.AreEqual(1, _prestige.PrestigeCount.CurrentValue);
        Assert.AreEqual(0, _prestige.RunWoodEarned.CurrentValue);
    }

    [Test]
    public void Requirement_GrowsAfterPrestige()
    {
        _wallet.AddWood(100);
        _prestige.TryPrestige();

        Assert.AreEqual(150, _prestige.RequiredWood);
        _wallet.AddWood(149);
        Assert.IsFalse(_prestige.CanPrestige);
    }

    [Test]
    public void MaxPrestiges_Blocks()
    {
        _wallet.AddWood(100);
        _prestige.TryPrestige();
        _wallet.AddWood(150);
        _prestige.TryPrestige();
        _wallet.AddWood(100000);

        Assert.IsTrue(_prestige.IsMaxed);
        Assert.IsFalse(_prestige.TryPrestige());
        Assert.AreEqual(2, _prestige.PrestigeCount.CurrentValue);
    }

    [Test]
    public void SaveAndLoad_KeepsCountAndRunWood()
    {
        _wallet.AddWood(100);
        _prestige.TryPrestige();
        _wallet.AddWood(40);
        SaveData _data = new();
        _prestige.Write(_data);

        Wallet _otherWallet = new();
        PrestigeService _loaded = new(_otherWallet, _upgrades, CreateSettings(100, 1.5f, 2, 1));
        _loaded.Load(_data);

        Assert.AreEqual(1, _loaded.PrestigeCount.CurrentValue);
        Assert.AreEqual(40, _loaded.RunWoodEarned.CurrentValue);
        _loaded.Dispose();
        _otherWallet.Dispose();
    }
}
