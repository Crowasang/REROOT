using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 다른 게임에서 흔한 강화 효과들: 치명타 피해, 두 번 베기, 쓰러질 때 주변 피해(Splinter), 목재 두 배
public class HitEffectsTests
{
    private sealed class FakeTarget : IDamageable
    {
        public int Hp;
        public bool CanTakeDamage => Hp > 0;
        public void TakeDamage(int _damage) => Hp -= _damage;
    }

    [Test]
    public void Deal_ReportsFelled_OnlyWhenThisHitFells()
    {
        var _target = new FakeTarget { Hp = 10 };

        DamageHit _first = PlayerHit.Deal(_target, 4, 0f, 2f, Vector3.zero);
        DamageHit _second = PlayerHit.Deal(_target, 6, 0f, 2f, Vector3.zero);

        Assert.IsFalse(_first.IsFelled);
        Assert.IsTrue(_second.IsFelled);
    }

    [Test]
    public void Splinter_DamageIsShareOfHit_AtLeastOne()
    {
        Assert.AreEqual(25, Splinter.Damage(100, 0.25f));
        Assert.AreEqual(1, Splinter.Damage(2, 0.25f));
        Assert.AreEqual(0, Splinter.Damage(100, 0f), "강화가 없으면 주변 피해도 없다");
    }

    [Test]
    public void LuckyDrop_DoublesWhenRollUnderChance()
    {
        Assert.AreEqual(20, LuckyDrop.Apply(10, 0.2f, 0.1f));
        Assert.AreEqual(10, LuckyDrop.Apply(10, 0.2f, 0.5f));
        Assert.AreEqual(10, LuckyDrop.Apply(10, 0f, 0f));
    }

    [Test]
    public void PlayerStats_CritMultiplierAndNewChances_FollowUpgrades()
    {
        var _wallet = new Wallet();
        UpgradeData _brutal = UpgradeTestUtil.CreateUpgrade("brutal", 2, 1);
        UpgradeTestUtil.SetFlatEffect(_brutal, StatType.CritMultiplier, 0.25f);
        UpgradeData _double = UpgradeTestUtil.CreateUpgrade("double", 4, 1);
        UpgradeTestUtil.SetFlatEffect(_double, StatType.DoubleStrikeChance, 0.05f);
        UpgradeData _splinter = UpgradeTestUtil.CreateUpgrade("splinter", 2, 1);
        UpgradeTestUtil.SetFlatEffect(_splinter, StatType.SplinterDamage, 0.25f);
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(null, _brutal, _double, _splinter);
        var _upgrades = new UpgradeService(_catalog, _wallet);
        var _prestige = new PrestigeService(_wallet, _upgrades, PrestigeTestUtil.CreateSettings());
        var _statService = new StatService(_catalog, _upgrades, _prestige);
        var _data = ScriptableObject.CreateInstance<PlayerStatsData>();
        var _stats = new PlayerStats(_data, _statService, new FakeSessionTimer(), ScriptableObject.CreateInstance<SessionSettings>());
        Assert.AreEqual(2f, _stats.CritMultiplier, 0.0001f);

        _wallet.AddWood(10);
        _upgrades.TryPurchase(_brutal);
        _upgrades.TryPurchase(_brutal);
        _upgrades.TryPurchase(_double);
        _upgrades.TryPurchase(_splinter);

        Assert.AreEqual(2.5f, _stats.CritMultiplier, 0.0001f);
        Assert.AreEqual(0.05f, _stats.DoubleStrikeChance.CurrentValue, 0.0001f);
        Assert.AreEqual(0.25f, _stats.SplinterDamage.CurrentValue, 0.0001f);

        _stats.Dispose();
        _statService.Dispose();
        _prestige.Dispose();
        _upgrades.Dispose();
        _wallet.Dispose();
        Object.DestroyImmediate(_data);
    }
}
