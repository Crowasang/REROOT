using NUnit.Framework;

// 스테이지 해금·선택: 해금 강화를 사면 다음 스테이지가 열리고, 열린 스테이지 안에서만 고른다.
public class StageServiceTests
{
    private Wallet _wallet;
    private UpgradeData _unlock2;
    private UpgradeData _unlock3;
    private UpgradeService _upgrades;
    private StageData _stage1;
    private StageData _stage2;
    private StageData _stage3;
    private StageCatalog _catalog;
    private StageService _service;

    [SetUp]
    public void SetUp()
    {
        _wallet = new Wallet();
        _unlock2 = UpgradeTestUtil.CreateUpgrade("unlock_2", 1, 10);
        _unlock3 = UpgradeTestUtil.CreateUpgrade("unlock_3", 1, 10, _unlock2);
        _upgrades = new UpgradeService(UpgradeTestUtil.CreateCatalog(null, _unlock2, _unlock3), _wallet);
        _stage1 = StageTestUtil.CreateStage("Stage 1", 1);
        _stage2 = StageTestUtil.CreateStage("Stage 2", 2, _unlock2);
        _stage3 = StageTestUtil.CreateStage("Stage 3", 3, _unlock3);
        _catalog = StageTestUtil.CreateCatalog(_stage1, _stage2, _stage3);
    }

    [TearDown]
    public void TearDown()
    {
        _service?.Dispose();
        _upgrades.Dispose();
        _wallet.Dispose();
    }

    private void CreateService()
    {
        _service = new StageService(_upgrades, _catalog);
    }

    [Test]
    public void Initially_OnlyFirstStage()
    {
        CreateService();

        Assert.AreEqual(_stage1, _service.Selected.CurrentValue);
        Assert.IsFalse(_service.HasPrevious);
        Assert.IsFalse(_service.HasNext);
    }

    [Test]
    public void Select_JumpsToAnyUnlockedStage()
    {
        CreateService();
        _wallet.AddWood(20);
        _upgrades.TryPurchase(_unlock2);
        _upgrades.TryPurchase(_unlock3);
        Assert.AreEqual(_stage3, _service.Selected.CurrentValue);

        _service.Select(_stage1);

        Assert.AreEqual(_stage1, _service.Selected.CurrentValue);
    }

    [Test]
    public void Select_LockedStage_Ignored()
    {
        CreateService();

        _service.Select(_stage3);

        Assert.AreEqual(_stage1, _service.Selected.CurrentValue);
    }

    [Test]
    public void Stages_ListsAllInOrder_WithUnlockState()
    {
        CreateService();
        _wallet.AddWood(10);
        _upgrades.TryPurchase(_unlock2);

        CollectionAssert.AreEqual(new[] { _stage1, _stage2, _stage3 }, _service.Stages);
        Assert.IsTrue(_service.IsUnlocked(_stage1));
        Assert.IsTrue(_service.IsUnlocked(_stage2));
        Assert.IsFalse(_service.IsUnlocked(_stage3));
    }

    [Test]
    public void LockedStage_CannotBeSelected()
    {
        CreateService();

        _service.SelectNext();

        Assert.AreEqual(_stage1, _service.Selected.CurrentValue);
    }

    [Test]
    public void BuyingUnlock_SelectsNewStage()
    {
        CreateService();
        _wallet.AddWood(10);

        Assert.IsTrue(_upgrades.TryPurchase(_unlock2));

        Assert.AreEqual(_stage2, _service.Selected.CurrentValue);
        Assert.IsTrue(_service.HasPrevious);
        Assert.IsFalse(_service.HasNext);
    }

    [Test]
    public void PreviousAndNext_MoveWithinUnlocked()
    {
        UpgradeTestUtil.SetLevel(_upgrades, _unlock2, 1);
        UpgradeTestUtil.SetLevel(_upgrades, _unlock3, 1);
        CreateService();

        _service.SelectPrevious();
        Assert.AreEqual(_stage2, _service.Selected.CurrentValue);
        _service.SelectPrevious();
        Assert.AreEqual(_stage1, _service.Selected.CurrentValue);
        _service.SelectPrevious();
        Assert.AreEqual(_stage1, _service.Selected.CurrentValue);
        _service.SelectNext();
        Assert.AreEqual(_stage2, _service.Selected.CurrentValue);
    }

    [Test]
    public void LoadedSave_SelectsHighestUnlocked()
    {
        UpgradeTestUtil.SetLevel(_upgrades, _unlock2, 1);
        CreateService();

        Assert.AreEqual(_stage2, _service.Selected.CurrentValue);
    }

    [Test]
    public void LoadAfterCreate_SelectsHighestUnlocked()
    {
        // 세이브가 서비스보다 늦게 불러와져도 열린 스테이지를 따라간다.
        CreateService();

        UpgradeTestUtil.SetLevel(_upgrades, _unlock2, 1);
        UpgradeTestUtil.SetLevel(_upgrades, _unlock3, 1);

        Assert.AreEqual(_stage3, _service.Selected.CurrentValue);
    }

    [Test]
    public void LevelsReset_FallsBackToOpenStage()
    {
        // 환생 등으로 해금이 사라지면 열린 스테이지로 돌아간다.
        UpgradeTestUtil.SetLevel(_upgrades, _unlock2, 1);
        CreateService();

        UpgradeTestUtil.SetLevel(_upgrades, _unlock2, 0);

        Assert.AreEqual(_stage1, _service.Selected.CurrentValue);
    }
}
