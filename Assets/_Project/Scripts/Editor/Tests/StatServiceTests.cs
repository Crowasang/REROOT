using NUnit.Framework;
using R3;

// 최종 수치 = (기본값 + flat) × (1 + percent) × 환생 배율(공격력만)
public class StatServiceTests
{
    private Wallet _wallet;
    private UpgradeData _axe;
    private UpgradeService _upgrades;
    private PrestigeService _prestige;
    private StatService _stats;

    [SetUp]
    public void SetUp()
    {
        _wallet = new Wallet();
        _axe = UpgradeTestUtil.CreateUpgrade("axe", 10, 10);
        UpgradeTestUtil.SetFlatEffect(_axe, StatType.AttackDamage, 5f);
        _upgrades = new UpgradeService(UpgradeTestUtil.CreateCatalog(null, _axe), _wallet);
        PrestigeSettings _settings = PrestigeTestUtil.CreateSettings(100, 1f, 4, 1);
        PrestigeTestUtil.SetGrowth(_settings, 0, 1f);
        _prestige = new PrestigeService(_wallet, _upgrades, _settings);
        _stats = new StatService(UpgradeTestUtil.CreateCatalog(null, _axe), _upgrades, _prestige);
    }

    [TearDown]
    public void TearDown()
    {
        _stats.Dispose();
        _prestige.Dispose();
        _upgrades.Dispose();
        _wallet.Dispose();
    }

    [Test]
    public void Damage_MultipliedByPrestige()
    {
        Assert.AreEqual(10f, _stats.Evaluate(StatType.AttackDamage, 10f));

        _wallet.AddWood(100);
        _prestige.TryPrestige();

        Assert.AreEqual(20f, _stats.Evaluate(StatType.AttackDamage, 10f));
    }

    [Test]
    public void Damage_FlatAddedBeforeMultiplier()
    {
        _wallet.AddWood(100);
        _prestige.TryPrestige();
        _wallet.AddWood(10);
        Assert.IsTrue(_upgrades.TryPurchase(_axe));

        Assert.AreEqual(30f, _stats.Evaluate(StatType.AttackDamage, 10f));
    }

    [Test]
    public void OtherStats_NotMultiplied()
    {
        _wallet.AddWood(100);
        _prestige.TryPrestige();

        Assert.AreEqual(5f, _stats.Evaluate(StatType.MoveSpeed, 5f));
    }

    [Test]
    public void Prestige_NotifiesChanged()
    {
        int _changes = 0;
        using var _subscription = _stats.OnChanged.Subscribe(_ => _changes++);

        _prestige.Load(new SaveData { PrestigeCount = 2 });

        Assert.Greater(_changes, 0);
        Assert.AreEqual(30f, _stats.Evaluate(StatType.AttackDamage, 10f));
    }
}
