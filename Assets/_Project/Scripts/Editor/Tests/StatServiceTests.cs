using NUnit.Framework;
using R3;

// 최종 수치 = (기본값 + flat) × (1 + percent)
public class StatServiceTests
{
    private Wallet _wallet;
    private UpgradeData _axe;
    private UpgradeService _upgrades;
    private StatService _stats;

    [SetUp]
    public void SetUp()
    {
        _wallet = new Wallet();
        _axe = UpgradeTestUtil.CreateUpgrade("axe", 10, 10);
        UpgradeTestUtil.SetFlatEffect(_axe, StatType.AttackDamage, 5f);
        _upgrades = new UpgradeService(UpgradeTestUtil.CreateCatalog(null, _axe), _wallet);
        _stats = new StatService(UpgradeTestUtil.CreateCatalog(null, _axe), _upgrades);
    }

    [TearDown]
    public void TearDown()
    {
        _stats.Dispose();
        _upgrades.Dispose();
        _wallet.Dispose();
    }

    [Test]
    public void NoUpgrade_ReturnsBaseValue()
    {
        Assert.AreEqual(10f, _stats.Evaluate(StatType.AttackDamage, 10f));
        Assert.AreEqual(5f, _stats.Evaluate(StatType.MoveSpeed, 5f));
    }

    [Test]
    public void Flat_AddedToBaseValue()
    {
        _wallet.AddWood(10);
        Assert.IsTrue(_upgrades.TryPurchase(_axe));

        Assert.AreEqual(15f, _stats.Evaluate(StatType.AttackDamage, 10f));
        Assert.AreEqual(5f, _stats.Evaluate(StatType.MoveSpeed, 5f), "다른 스탯은 그대로");
    }

    [Test]
    public void Purchase_NotifiesChanged()
    {
        int _changes = 0;
        using var _subscription = _stats.OnChanged.Subscribe(_ => _changes++);

        _wallet.AddWood(10);
        _upgrades.TryPurchase(_axe);

        Assert.Greater(_changes, 0);
    }

    [Test]
    public void Effect_AppliesFromStartLevel()
    {
        // 2단계부터 붙는 효과: 1단계 0, 2단계 1, 3단계 2
        UpgradeData _chain = UpgradeTestUtil.CreateUpgrade("chain", 3, 1);
        UpgradeTestUtil.SetFlatEffect(_chain, StatType.LightningChains, 1f, 2);
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(null, _chain);
        UpgradeService _service = new(_catalog, _wallet);
        StatService _chainStats = new(_catalog, _service);
        _wallet.AddWood(10);

        _service.TryPurchase(_chain);
        Assert.AreEqual(0f, _chainStats.Evaluate(StatType.LightningChains, 0f));
        _service.TryPurchase(_chain);
        Assert.AreEqual(1f, _chainStats.Evaluate(StatType.LightningChains, 0f));
        _service.TryPurchase(_chain);
        Assert.AreEqual(2f, _chainStats.Evaluate(StatType.LightningChains, 0f));
        _chainStats.Dispose();
        _service.Dispose();
    }
}
