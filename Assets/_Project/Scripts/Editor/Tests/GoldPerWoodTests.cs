using NUnit.Framework;
using UnityEditor;

// 목재당 골드의 인원 보정: 여럿이면 빨리 벌어 게임이 짧아지므로 사람이 늘수록 덜 준다. 혼자는 모든 일을 도맡아 오래 걸리므로 조금 더 준다.
public class GoldPerWoodTests
{
    private const string PATH = "Assets/_Project/Data/Coop/CoopSettings_01_Default.asset";

    private StatService _stats;
    private UpgradeService _upgrades;
    private Wallet _wallet;
    private CoopSettings _settings;

    [SetUp]
    public void SetUp()
    {
        _wallet = new Wallet();
        UpgradeData _timber = UpgradeTestUtil.CreateUpgrade("timber", 1, 1);
        UpgradeTestUtil.SetFlatEffect(_timber, StatType.MoneyPerWood, 4f);
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(null, _timber);
        _upgrades = new UpgradeService(_catalog, _wallet);
        _stats = new StatService(_catalog, _upgrades);
        _settings = AssetDatabase.LoadAssetAtPath<CoopSettings>(PATH);
        _wallet.AddWood(1);
        Assert.IsTrue(_upgrades.TryPurchase(_timber));
    }

    [TearDown]
    public void TearDown()
    {
        _stats.Dispose();
        _upgrades.Dispose();
        _wallet.Dispose();
    }

    // 강화까지 더한 목재당 골드(기본 1 + 4)에 인원 배율을 곱한다.
    [TestCase(1, 1.8f)]
    [TestCase(2, 0.8f)]
    [TestCase(3, 0.6f)]
    [TestCase(4, 0.475f)]
    public void Evaluate_ScalesByPlayers(int _players, float _expected)
        => Assert.AreEqual(_expected, GoldPerWood.Evaluate(_stats, _settings, _players), 0.001f);
}
