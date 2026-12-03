using NUnit.Framework;

// 스테이지 해금 순서: 바로 앞 스테이지가 열려 있어야 다음 스테이지 해금을 살 수 있다.
public class StageUnlockOrderTests
{
    private Wallet _wallet;
    private UpgradeData _unlock2;
    private UpgradeData _unlock3;
    private UpgradeData _other;
    private StageData _stage1;
    private StageData _stage2;
    private StageData _stage3;
    private StageCatalog _stages;
    private UpgradeService _service;

    [SetUp]
    public void SetUp()
    {
        _wallet = new Wallet();
        _unlock2 = UpgradeTestUtil.CreateUpgrade("unlock_2", 1, 10);
        _unlock3 = UpgradeTestUtil.CreateUpgrade("unlock_3", 1, 10);
        _other = UpgradeTestUtil.CreateUpgrade("other", 5, 10);
        _stage1 = StageTestUtil.CreateStage("Stage 1", 1);
        _stage2 = StageTestUtil.CreateStage("Stage 2", 2, _unlock2);
        _stage3 = StageTestUtil.CreateStage("Stage 3", 3, _unlock3);
        _stages = StageTestUtil.CreateCatalog(_stage1, _stage2, _stage3);
        _service = new UpgradeService(UpgradeTestUtil.CreateCatalog(null, _unlock2, _unlock3, _other), _wallet);
    }

    [TearDown]
    public void TearDown()
    {
        _service.Dispose();
        _wallet.Dispose();
    }

    [Test]
    public void PreviousStage_OfStageUnlock_IsStageBefore()
    {
        Assert.AreEqual(_stage2, StageUnlockOrder.PreviousStage(_stages.Stages, _unlock3));
        Assert.AreEqual(_stage1, StageUnlockOrder.PreviousStage(_stages.Stages, _unlock2));
    }

    [Test]
    public void PreviousStage_NotStageUnlock_Null()
    {
        Assert.IsNull(StageUnlockOrder.PreviousStage(_stages.Stages, _other));
        Assert.IsNull(StageUnlockOrder.PreviousStage(_stages.Stages, null));
    }

    [Test]
    public void IsPreviousStageOpen_FirstStageAlwaysOpen()
    {
        // 1스테이지는 처음부터 열려 있어서 2스테이지 해금은 바로 살 수 있다.
        Assert.IsTrue(StageUnlockOrder.IsPreviousStageOpen(_service, _stages.Stages, _unlock2));
    }

    [Test]
    public void IsPreviousStageOpen_FalseUntilPreviousUnlockBought()
    {
        Assert.IsFalse(StageUnlockOrder.IsPreviousStageOpen(_service, _stages.Stages, _unlock3));

        UpgradeTestUtil.SetLevel(_service, _unlock2, 1);

        Assert.IsTrue(StageUnlockOrder.IsPreviousStageOpen(_service, _stages.Stages, _unlock3));
    }

    [Test]
    public void IsPreviousStageOpen_NotStageUnlock_True()
    {
        Assert.IsTrue(StageUnlockOrder.IsPreviousStageOpen(_service, _stages.Stages, _other));
    }
}
