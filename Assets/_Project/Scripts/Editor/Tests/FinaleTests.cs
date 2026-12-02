using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 막판 몰아치기: 세션 마지막 몇 초 동안 공격력(Second Wind)과 목재(Final Harvest)가 오른다. 세션 시간은 늘리지 않는다.
public class FinaleTests
{
    [Test]
    public void IsActive_OnlyInLastSecondsOfRunningSession()
    {
        Assert.IsFalse(Finale.IsActive(20f, 10f));
        Assert.IsTrue(Finale.IsActive(10f, 10f));
        Assert.IsTrue(Finale.IsActive(0.5f, 10f));
        Assert.IsFalse(Finale.IsActive(0f, 10f), "세션이 끝났거나 시작 전이면 꺼진다");
    }

    [Test]
    public void Multiplier_AddsBonusOnlyWhenActive()
    {
        Assert.AreEqual(1.5f, Finale.Multiplier(true, 0.5f), 0.0001f);
        Assert.AreEqual(1f, Finale.Multiplier(false, 0.5f), 0.0001f);
    }

    [Test]
    public void PlayerStats_DamageRisesInFinale()
    {
        var _wallet = new Wallet();
        UpgradeData _secondWind = UpgradeTestUtil.CreateUpgrade("second_wind", 4, 1);
        UpgradeTestUtil.SetFlatEffect(_secondWind, StatType.FinaleDamage, 0.5f);
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(null, _secondWind);
        var _upgrades = new UpgradeService(_catalog, _wallet);
        var _prestige = new PrestigeService(_wallet, _upgrades, PrestigeTestUtil.CreateSettings());
        var _statService = new StatService(_catalog, _upgrades, _prestige);
        var _data = ScriptableObject.CreateInstance<PlayerStatsData>();
        SerializedObject _dataSerialized = new(_data);
        _dataSerialized.FindProperty("_damage").intValue = 10;
        _dataSerialized.ApplyModifiedPropertiesWithoutUndo();
        var _session = ScriptableObject.CreateInstance<SessionSettings>();
        var _timer = new FakeSessionTimer();
        var _stats = new PlayerStats(_data, _statService, _timer, _session);
        _wallet.AddWood(1);
        _upgrades.TryPurchase(_secondWind);

        _timer.Begin(20f);
        Assert.AreEqual(10, _stats.Damage.CurrentValue);

        _timer.RemainingTime.Value = 9f;
        Assert.AreEqual(15, _stats.Damage.CurrentValue);

        _timer.RemainingTime.Value = 0f;
        Assert.AreEqual(10, _stats.Damage.CurrentValue);

        _stats.Dispose();
        _statService.Dispose();
        _prestige.Dispose();
        _upgrades.Dispose();
        _wallet.Dispose();
        Object.DestroyImmediate(_data);
        Object.DestroyImmediate(_session);
    }
}
