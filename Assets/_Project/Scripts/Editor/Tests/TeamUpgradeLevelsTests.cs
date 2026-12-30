using NUnit.Framework;
using UnityEngine;

// 협동 팀 강화 레벨을 카탈로그 순서의 숫자 목록으로 주고받는 계산.
public class TeamUpgradeLevelsTests
{
    private UpgradeData _bag;
    private UpgradeData _grinder;
    private UpgradeCatalog _catalog;
    private Wallet _wallet;
    private UpgradeService _service;

    [SetUp]
    public void SetUp()
    {
        _bag = UpgradeTestUtil.CreateUpgrade("bag", 5);
        _grinder = UpgradeTestUtil.CreateUpgrade("grinder", 3);
        _catalog = UpgradeTestUtil.CreateCatalog(null, _bag, _grinder);
        _wallet = new Wallet();
        _service = new UpgradeService(_catalog, _wallet);
    }

    [TearDown]
    public void TearDown()
    {
        _service.Dispose();
        _wallet.Dispose();
        Object.DestroyImmediate(_bag);
        Object.DestroyImmediate(_grinder);
        Object.DestroyImmediate(_catalog);
    }

    [Test]
    public void Capture_ListsLevelsInCatalogOrder()
    {
        UpgradeTestUtil.SetLevel(_service, _grinder, 2);

        CollectionAssert.AreEqual(new[] { 0, 2 }, TeamUpgradeLevels.Capture(_catalog, _service));
    }

    [Test]
    public void ToSaveData_RestoresLevelsOnAnotherService()
    {
        using Wallet _otherWallet = new();
        using UpgradeService _other = new(_catalog, _otherWallet);

        _other.Load(TeamUpgradeLevels.ToSaveData(_catalog, new[] { 3, 1 }));

        Assert.AreEqual(3, _other.GetLevel(_bag));
        Assert.AreEqual(1, _other.GetLevel(_grinder));
    }

    [Test]
    public void ToSaveData_IgnoresExtraEntriesAndZeroLevels()
    {
        SaveData _data = TeamUpgradeLevels.ToSaveData(_catalog, new[] { 0, 1, 7 });

        Assert.AreEqual(1, _data.UpgradeLevels.Count);
        Assert.AreEqual(1, _data.UpgradeLevels["grinder"]);
    }

    [Test]
    public void IndexOf_And_At_RoundTrip()
    {
        int _index = TeamUpgradeLevels.IndexOf(_catalog, _grinder);

        Assert.AreEqual(1, _index);
        Assert.AreSame(_grinder, TeamUpgradeLevels.At(_catalog, _index));
    }

    [Test]
    public void At_OutOfRange_ReturnsNull()
    {
        Assert.IsNull(TeamUpgradeLevels.At(_catalog, -1));
        Assert.IsNull(TeamUpgradeLevels.At(_catalog, 2));
    }

    [Test]
    public void IndexOf_Unknown_ReturnsMinusOne()
    {
        UpgradeData _other = UpgradeTestUtil.CreateUpgrade("other");

        Assert.AreEqual(-1, TeamUpgradeLevels.IndexOf(_catalog, _other));
        Assert.AreEqual(-1, TeamUpgradeLevels.IndexOf(_catalog, null));
        Object.DestroyImmediate(_other);
    }

    // 두 사람이 동시에 누르거나 빠르게 두 번 눌러도, 화면에서 본 값의 한 칸만 산다.
    [Test]
    public void TryPurchaseSeen_SecondRequestForSameLevel_BuysNothing()
    {
        _wallet.AddWood(1000);

        Assert.IsTrue(TeamUpgradeLevels.TryPurchaseSeen(_service, _bag, 0));
        long _left = _wallet.Wood.CurrentValue;

        Assert.IsFalse(TeamUpgradeLevels.TryPurchaseSeen(_service, _bag, 0));
        Assert.AreEqual(1, _service.GetLevel(_bag));
        Assert.AreEqual(_left, _wallet.Wood.CurrentValue);
        Assert.IsTrue(TeamUpgradeLevels.TryPurchaseSeen(_service, _bag, 1));
    }

    [Test]
    public void TryPurchaseSeen_NoUpgrade_False() => Assert.IsFalse(TeamUpgradeLevels.TryPurchaseSeen(_service, null, 0));
}
