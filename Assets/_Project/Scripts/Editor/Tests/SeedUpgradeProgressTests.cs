using System.Collections.Generic;
using NUnit.Framework;

// 씨앗 강화를 전부 최대로 샀는지(마지막 숲 판정). 돈 강화는 보지 않는다.
public class SeedUpgradeProgressTests
{
    private static UpgradeData Seed(string _id, int _maxLevel = 1)
    {
        UpgradeData _upgrade = UpgradeTestUtil.CreateUpgrade(_id, _maxLevel);
        UpgradeTestUtil.SetCurrency(_upgrade, UpgradeCurrency.Seed);
        return _upgrade;
    }

    [Test]
    public void AllOwned_AllSeedMax_True()
    {
        UpgradeData _a = Seed("a");
        UpgradeData _b = Seed("b", 2);
        Dictionary<UpgradeData, int> _levels = new() { { _a, 1 }, { _b, 2 } };

        Assert.IsTrue(SeedUpgradeProgress.AllOwned(new[] { _a, _b }, _u => _levels[_u]));
    }

    [Test]
    public void AllOwned_OneMissing_False()
    {
        UpgradeData _a = Seed("a");
        UpgradeData _b = Seed("b", 2);
        Dictionary<UpgradeData, int> _levels = new() { { _a, 1 }, { _b, 1 } };

        Assert.IsFalse(SeedUpgradeProgress.AllOwned(new[] { _a, _b }, _u => _levels[_u]));
    }

    [Test]
    public void AllOwned_IgnoresWoodUpgrades()
    {
        UpgradeData _seed = Seed("a");
        UpgradeData _wood = UpgradeTestUtil.CreateUpgrade("w", 3);
        Dictionary<UpgradeData, int> _levels = new() { { _seed, 1 }, { _wood, 0 } };

        Assert.IsTrue(SeedUpgradeProgress.AllOwned(new[] { _seed, _wood }, _u => _levels[_u]));
    }

    [Test]
    public void AllOwned_NoSeedUpgrades_False()
    {
        UpgradeData _wood = UpgradeTestUtil.CreateUpgrade("w", 3);

        Assert.IsFalse(SeedUpgradeProgress.AllOwned(new[] { _wood }, _ => 3));
    }

    [Test]
    public void AllOwned_SkipsNullEntries()
    {
        UpgradeData _a = Seed("a");

        Assert.IsTrue(SeedUpgradeProgress.AllOwned(new[] { null, _a }, _ => 1));
    }
}
