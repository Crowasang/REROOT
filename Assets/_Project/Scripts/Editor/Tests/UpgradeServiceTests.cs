using NUnit.Framework;

// UpgradeService의 열림 판정(선행 강화)과 구매 제한
public class UpgradeServiceTests
{
    private Wallet _wallet;

    [SetUp]
    public void SetUp()
    {
        _wallet = new Wallet();
        _wallet.AddWood(1000);
    }

    [TearDown]
    public void TearDown()
    {
        _wallet.Dispose();
    }

    [Test]
    public void IsUnlocked_NoPrerequisites_True()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeService _service = CreateService(_root);

        Assert.IsTrue(_service.IsUnlocked(_root));
    }

    [Test]
    public void IsUnlocked_PrerequisiteNotBought_False()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeData _child = UpgradeTestUtil.CreateUpgrade("child", 10, 10, _root);
        UpgradeService _service = CreateService(_root, _child);

        Assert.IsFalse(_service.IsUnlocked(_child));
    }

    [Test]
    public void IsUnlocked_OneOfTwoBought_False()
    {
        UpgradeData _a = UpgradeTestUtil.CreateUpgrade("a");
        UpgradeData _b = UpgradeTestUtil.CreateUpgrade("b");
        UpgradeData _merge = UpgradeTestUtil.CreateUpgrade("merge", 1, 10, _a, _b);
        UpgradeService _service = CreateService(_a, _b, _merge);

        Assert.IsTrue(_service.TryPurchase(_a));

        Assert.IsFalse(_service.IsUnlocked(_merge));
    }

    [Test]
    public void IsUnlocked_AllBought_True()
    {
        UpgradeData _a = UpgradeTestUtil.CreateUpgrade("a");
        UpgradeData _b = UpgradeTestUtil.CreateUpgrade("b");
        UpgradeData _merge = UpgradeTestUtil.CreateUpgrade("merge", 1, 10, _a, _b);
        UpgradeService _service = CreateService(_a, _b, _merge);

        Assert.IsTrue(_service.TryPurchase(_a));
        Assert.IsTrue(_service.TryPurchase(_b));

        Assert.IsTrue(_service.IsUnlocked(_merge));
    }

    [Test]
    public void CanPurchase_LockedWithEnoughWood_False()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeData _child = UpgradeTestUtil.CreateUpgrade("child", 10, 10, _root);
        UpgradeService _service = CreateService(_root, _child);

        Assert.IsFalse(_service.CanPurchase(_child));
    }

    [Test]
    public void TryPurchase_Locked_DoesNotSpendWood()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeData _child = UpgradeTestUtil.CreateUpgrade("child", 10, 10, _root);
        UpgradeService _service = CreateService(_root, _child);

        Assert.IsFalse(_service.TryPurchase(_child));
        Assert.AreEqual(1000, _wallet.Wood.CurrentValue);
        Assert.AreEqual(0, _service.GetLevel(_child));
    }

    private UpgradeService CreateService(params UpgradeData[] _upgrades)
    {
        return new UpgradeService(UpgradeTestUtil.CreateCatalog(null, _upgrades), _wallet);
    }
}
