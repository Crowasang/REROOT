using System.Collections.Generic;
using NUnit.Framework;
using R3;

// 재화: 목재(일반)와 세계수의 씨앗(환생). 환생하면 목재만 0이 된다.
public class WalletTests
{
    private Wallet _wallet;

    [SetUp]
    public void SetUp()
    {
        _wallet = new Wallet();
    }

    [TearDown]
    public void TearDown()
    {
        _wallet.Dispose();
    }

    [Test]
    public void Seeds_AddAndSpend()
    {
        _wallet.AddSeeds(2);

        Assert.IsTrue(_wallet.TrySpendSeeds(1));
        Assert.AreEqual(1, _wallet.Seeds.CurrentValue);
        Assert.IsFalse(_wallet.TrySpendSeeds(2));
        Assert.AreEqual(1, _wallet.Seeds.CurrentValue);
    }

    [Test]
    public void ClearWood_KeepsSeeds()
    {
        _wallet.AddWood(500);
        _wallet.AddSeeds(1);

        _wallet.ClearWood();

        Assert.AreEqual(0, _wallet.Wood.CurrentValue);
        Assert.AreEqual(1, _wallet.Seeds.CurrentValue);
    }

    [Test]
    public void AddWood_ReportsEarnedAmount()
    {
        List<long> _earned = new();
        using var _ = _wallet.OnWoodEarned.Subscribe(_earned.Add);

        _wallet.AddWood(30);
        _wallet.TrySpendWood(10);
        _wallet.ClearWood();

        CollectionAssert.AreEqual(new[] { 30L }, _earned);
    }

    [Test]
    public void SaveAndLoad_KeepsSeeds()
    {
        _wallet.AddWood(70);
        _wallet.AddSeeds(3);
        SaveData _data = new();
        _wallet.Write(_data);

        Wallet _loaded = new();
        _loaded.Load(_data);

        Assert.AreEqual(70, _loaded.Wood.CurrentValue);
        Assert.AreEqual(3, _loaded.Seeds.CurrentValue);
        _loaded.Dispose();
    }

    [Test]
    public void Wood_PastIntMax_KeepsExactTotal()
    {
        _wallet.AddWood(2_000_000_000L);
        _wallet.AddWood(2_000_000_000L);

        Assert.AreEqual(4_000_000_000L, _wallet.Wood.CurrentValue);
        Assert.IsTrue(_wallet.TrySpendWood(3_500_000_000L));
        Assert.AreEqual(500_000_000L, _wallet.Wood.CurrentValue);
    }
}
