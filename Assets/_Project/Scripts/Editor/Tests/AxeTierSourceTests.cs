using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 도끼 카드 구매·REROOT 초기화·접속 때 레벨 불러오기에 따라 손에 든 도끼 번호가 바뀐다.
public class AxeTierSourceTests
{
    private Wallet _wallet;
    private UpgradeData _steel;
    private UpgradeService _upgrades;
    private StatService _stats;
    private AxeTierSource _source;

    [SetUp]
    public void SetUp()
    {
        _wallet = new Wallet();
        _wallet.AddWood(1000);
        _steel = UpgradeTestUtil.CreateUpgrade("steel", 1, 10);
        UpgradeTestUtil.SetFlatEffect(_steel, StatType.AxeTier, 1f);
        _upgrades = new UpgradeService(UpgradeTestUtil.CreateCatalog(null, _steel), _wallet);
        _stats = new StatService(UpgradeTestUtil.CreateCatalog(null, _steel), _upgrades);
        _source = new AxeTierSource(_stats, CreateSettings(3));
    }

    [TearDown]
    public void TearDown()
    {
        _source.Dispose();
        _stats.Dispose();
        _upgrades.Dispose();
        _wallet.Dispose();
    }

    [Test]
    public void Start_Rustic() => Assert.AreEqual(0, _source.Index.CurrentValue);

    [Test]
    public void Purchase_AxeCard_NextAxe()
    {
        _upgrades.TryPurchase(_steel);

        Assert.AreEqual(1, _source.Index.CurrentValue);
    }

    [Test]
    public void ResetRunUpgrades_BackToRustic()
    {
        _upgrades.TryPurchase(_steel);

        _upgrades.ResetRunUpgrades();

        Assert.AreEqual(0, _source.Index.CurrentValue);
    }

    [Test]
    public void Load_HostLevels_LateJoinerGetsAxe()
    {
        _upgrades.Load(new SaveData { UpgradeLevels = new Dictionary<string, int> { { "steel", 1 } } });

        Assert.AreEqual(1, _source.Index.CurrentValue);
    }

    private static AxeSkinSettings CreateSettings(int _count)
    {
        var _settings = ScriptableObject.CreateInstance<AxeSkinSettings>();
        var _serialized = new SerializedObject(_settings);
        _serialized.FindProperty("_skins").arraySize = _count;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _settings;
    }
}
