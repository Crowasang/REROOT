using NUnit.Framework;
using UnityEditor;
using R3;

// 강화 단계: 구매, 엔딩 확인·다시 보기, 숲으로 돌아가기
public class UpgradeStateTests
{
    private Wallet _wallet;
    private UpgradeData _root;
    private UpgradeData _ending;
    private UpgradeService _service;
    private FakeUpgradeTreeView _view;
    private FakeSceneLoader _sceneLoader;
    private FakeGameStateMachine _owner;
    private StageService _stages;
    private PrestigeService _prestige;
    private UpgradeCatalog _catalog;
    private UpgradeState _state;

    [SetUp]
    public void SetUp()
    {
        _wallet = new Wallet();
        _root = UpgradeTestUtil.CreateUpgrade("root", 10, 10);
        _ending = UpgradeTestUtil.CreateUpgrade("ending", 1, 100, _root);
        _catalog = UpgradeTestUtil.CreateCatalog(_ending, _root, _ending);
        _service = new UpgradeService(_catalog, _wallet);
        // root를 사면 Stage 2가 열린다.
        _stages = new StageService(_service, StageTestUtil.CreateCatalog(
            StageTestUtil.CreateStage("Stage 1", 1),
            StageTestUtil.CreateStage("Stage 2", 2, _root)));
        // 이번 회차에 목재 1,000을 벌면 환생할 수 있다(다른 테스트의 목재가 조건을 채우지 않게 크게 둔다).
        _prestige = new PrestigeService(_wallet, _service, PrestigeTestUtil.CreateSettings(1000));
        _view = new FakeUpgradeTreeView();
        _sceneLoader = new FakeSceneLoader();
        _owner = new FakeGameStateMachine();
        _state = new UpgradeState(_service, _wallet, _catalog, _view, _sceneLoader, _stages, _prestige);
    }

    [TearDown]
    public void TearDown()
    {
        _state.Exit();
        _prestige.Dispose();
        _stages.Dispose();
        _service.Dispose();
        _wallet.Dispose();
    }

    [Test]
    public void Enter_ShowsPrestigeProgress()
    {
        _wallet.AddWood(400);

        _state.Enter(_owner);

        Assert.AreEqual(400, _view.PrestigeRunWood);
        Assert.AreEqual(1000, _view.PrestigeRequired);
        Assert.IsFalse(_view.CanPrestige);
    }

    [Test]
    public void Prestige_LockedUntilStage_ShowsRequiredStage()
    {
        SerializedObject _named = new(_root);
        _named.FindProperty("_displayName").stringValue = "Deep Woods";
        _named.ApplyModifiedPropertiesWithoutUndo();
        PrestigeService _gated = new(_wallet, _service, PrestigeTestUtil.CreateSettings(0, 1.5f, 4, 1, _root));
        UpgradeState _gatedState = new(_service, _wallet, _catalog, _view, _sceneLoader, _stages, _gated);
        _wallet.AddWood(10);
        _gatedState.Enter(_owner);

        Assert.AreEqual("Deep Woods", _view.PrestigeRequiredStage);
        Assert.IsFalse(_view.CanPrestige);

        _view.NodeClicks.OnNext(_root);

        Assert.IsNull(_view.PrestigeRequiredStage);
        Assert.IsTrue(_view.CanPrestige);
        _gatedState.Exit();
        _gated.Dispose();
    }

    [Test]
    public void NodeNeedingPrestige_RejectedUntilEnoughPrestiges()
    {
        UpgradeTestUtil.SetRequiredPrestiges(_root, 1);
        _wallet.AddWood(100);
        _state.Enter(_owner);

        _view.NodeClicks.OnNext(_root);

        Assert.AreEqual(0, _service.GetLevel(_root));
        CollectionAssert.Contains(_view.Rejected, _root);

        _prestige.Load(new SaveData { PrestigeCount = 1 });
        _view.NodeClicks.OnNext(_root);

        Assert.AreEqual(1, _service.GetLevel(_root));
    }

    [Test]
    public void StageUnlock_RejectedUntilPreviousStageOpen()
    {
        // 3스테이지 해금은 다른 갈래에 있어도 2스테이지(root)를 먼저 열어야 살 수 있다.
        UpgradeData _unlock3 = UpgradeTestUtil.CreateUpgrade("unlock_3", 1, 10);
        UpgradeCatalog _catalog3 = UpgradeTestUtil.CreateCatalog(null, _root, _unlock3);
        UpgradeService _service3 = new(_catalog3, _wallet);
        StageService _stages3 = new(_service3, StageTestUtil.CreateCatalog(
            StageTestUtil.CreateStage("Stage 1", 1),
            StageTestUtil.CreateStage("Stage 2", 2, _root),
            StageTestUtil.CreateStage("Stage 3", 3, _unlock3)));
        UpgradeState _state3 = new(_service3, _wallet, _catalog3, _view, _sceneLoader, _stages3, _prestige);
        _wallet.AddWood(100);
        _state3.Enter(_owner);

        Assert.AreEqual(UpgradeNodeState.NeedsPreviousStage, _view.States[_unlock3]);
        Assert.AreEqual("Stage 2", _view.RequiredStages[_unlock3]);

        _view.NodeClicks.OnNext(_unlock3);

        Assert.AreEqual(0, _service3.GetLevel(_unlock3));
        CollectionAssert.Contains(_view.Rejected, _unlock3);

        _view.NodeClicks.OnNext(_root);
        _view.NodeClicks.OnNext(_unlock3);

        Assert.AreEqual(1, _service3.GetLevel(_unlock3));
        _state3.Exit();
        _stages3.Dispose();
        _service3.Dispose();
    }

    [Test]
    public void StageNameClick_ShowsAllStagesWithLockAndSelection()
    {
        _state.Enter(_owner);

        _view.StageNameClicks.OnNext(Unit.Default);

        Assert.IsTrue(_view.IsStageListShown);
        Assert.AreEqual(2, _view.StageList.Count);
        Assert.AreEqual("Stage 1", _view.StageList[0].Name);
        Assert.IsTrue(_view.StageList[0].IsUnlocked);
        Assert.IsTrue(_view.StageList[0].IsSelected);
        Assert.IsFalse(_view.StageList[1].IsUnlocked);
        Assert.IsFalse(_view.StageList[1].IsSelected);
    }

    [Test]
    public void StageList_LockedStageNeedingPrestige_ShowsRequiredCount()
    {
        UpgradeTestUtil.SetRequiredPrestiges(_root, 2);
        _state.Enter(_owner);

        _view.StageNameClicks.OnNext(Unit.Default);

        Assert.AreEqual(2, _view.StageList[1].RequiredPrestiges);
        Assert.AreEqual(0, _view.StageList[0].RequiredPrestiges);
    }

    [Test]
    public void StageListPick_SelectsStageAndCloses()
    {
        _wallet.AddWood(10);
        _state.Enter(_owner);
        _view.NodeClicks.OnNext(_root);
        Assert.AreEqual("Stage 2", _view.StageName);

        _view.StageNameClicks.OnNext(Unit.Default);
        _view.StageListPicks.OnNext(0);

        Assert.AreEqual("Stage 1", _view.StageName);
        Assert.IsFalse(_view.IsStageListShown);
    }

    [Test]
    public void StageListPick_Locked_KeepsSelectionAndList()
    {
        _state.Enter(_owner);
        _view.StageNameClicks.OnNext(Unit.Default);

        _view.StageListPicks.OnNext(1);

        Assert.AreEqual("Stage 1", _view.StageName);
        Assert.IsTrue(_view.IsStageListShown);
    }

    [Test]
    public void StageListClose_Hides()
    {
        _state.Enter(_owner);
        _view.StageNameClicks.OnNext(Unit.Default);

        _view.StageListCloses.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsStageListShown);
    }

    [Test]
    public void PrestigeClick_NotReady_NoConfirm()
    {
        _state.Enter(_owner);

        _view.PrestigeClicks.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsPrestigeConfirmShown);
    }

    [Test]
    public void PrestigeConfirm_PrestigesAndOpensRootsScreen()
    {
        _wallet.AddWood(1000);
        _state.Enter(_owner);
        Assert.IsTrue(_view.CanPrestige);

        _view.PrestigeClicks.OnNext(Unit.Default);
        Assert.IsTrue(_view.IsPrestigeConfirmShown);
        _view.PrestigeConfirms.OnNext(Unit.Default);

        Assert.AreEqual(1, _prestige.PrestigeCount.CurrentValue);
        Assert.AreEqual(1, _wallet.Seeds.CurrentValue);
        CollectionAssert.AreEqual(new[] { typeof(PrestigeState) }, _owner.Requested);
    }

    [Test]
    public void PrestigeCancel_KeepsEverything()
    {
        _wallet.AddWood(1000);
        _state.Enter(_owner);

        _view.PrestigeClicks.OnNext(Unit.Default);
        _view.PrestigeCancels.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsPrestigeConfirmShown);
        Assert.AreEqual(0, _prestige.PrestigeCount.CurrentValue);
        Assert.AreEqual(1000, _wallet.Wood.CurrentValue);
        CollectionAssert.IsEmpty(_owner.Requested);
    }

    [Test]
    public void Enter_ShowsSelectedStage()
    {
        _state.Enter(_owner);

        Assert.AreEqual("Stage 1", _view.StageName);
        Assert.IsFalse(_view.HasPreviousStage);
        Assert.IsFalse(_view.HasNextStage);
    }

    [Test]
    public void BuyingUnlock_ShowsNewStage()
    {
        _wallet.AddWood(10);
        _state.Enter(_owner);

        _view.NodeClicks.OnNext(_root);

        Assert.AreEqual("Stage 2", _view.StageName);
        Assert.IsTrue(_view.HasPreviousStage);
    }

    [Test]
    public void StageArrows_ChangeStage()
    {
        UpgradeTestUtil.SetLevel(_service, _root, 1);
        _state.Enter(_owner);

        _view.PreviousStageClicks.OnNext(Unit.Default);
        Assert.AreEqual("Stage 1", _view.StageName);
        Assert.IsTrue(_view.HasNextStage);

        _view.NextStageClicks.OnNext(Unit.Default);
        Assert.AreEqual("Stage 2", _view.StageName);
    }

    [Test]
    public void Enter_ShowsViewWithStates()
    {
        _wallet.AddWood(10);
        _state.Enter(_owner);

        Assert.IsTrue(_view.IsShown);
        Assert.AreEqual(10, _view.Wood);
        Assert.AreEqual(UpgradeNodeState.Affordable, _view.States[_root]);
        Assert.AreEqual(UpgradeNodeState.Hidden, _view.States[_ending]);
    }

    [Test]
    public void ClickAffordable_PurchasesAndRefreshes()
    {
        _wallet.AddWood(10);
        _state.Enter(_owner);

        _view.NodeClicks.OnNext(_root);

        Assert.AreEqual(1, _service.GetLevel(_root));
        CollectionAssert.Contains(_view.Purchased, _root);
        Assert.AreEqual(UpgradeNodeState.TooExpensive, _view.States[_ending]);
    }

    [Test]
    public void ClickTooExpensive_Rejects()
    {
        _state.Enter(_owner);

        _view.NodeClicks.OnNext(_root);

        Assert.AreEqual(0, _service.GetLevel(_root));
        CollectionAssert.Contains(_view.Rejected, _root);
    }

    [Test]
    public void ClickEnding_ShowsConfirmWithoutBuying()
    {
        _wallet.AddWood(110);
        _state.Enter(_owner);
        _view.NodeClicks.OnNext(_root);

        _view.NodeClicks.OnNext(_ending);

        Assert.IsTrue(_view.IsConfirmShown);
        Assert.AreEqual(0, _service.GetLevel(_ending));
        CollectionAssert.IsEmpty(_sceneLoader.Loaded);
    }

    [Test]
    public void ConfirmEnding_BuysAndLoadsEndingOnce()
    {
        _wallet.AddWood(110);
        _state.Enter(_owner);
        _view.NodeClicks.OnNext(_root);
        _view.NodeClicks.OnNext(_ending);

        _view.Confirms.OnNext(Unit.Default);
        _view.Confirms.OnNext(Unit.Default);
        _view.NodeClicks.OnNext(_ending);

        Assert.AreEqual(1, _service.GetLevel(_ending));
        CollectionAssert.AreEqual(new[] { SceneId.Ending }, _sceneLoader.Loaded);
        Assert.IsFalse(_view.IsConfirmShown);
    }

    [Test]
    public void CancelEnding_HidesConfirmAndKeepsWood()
    {
        _wallet.AddWood(110);
        _state.Enter(_owner);
        _view.NodeClicks.OnNext(_root);
        _view.NodeClicks.OnNext(_ending);

        _view.Cancels.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsConfirmShown);
        Assert.AreEqual(100, _wallet.Wood.CurrentValue);
        CollectionAssert.IsEmpty(_sceneLoader.Loaded);
    }

    [Test]
    public void ClickOwnedEnding_ReplaysWithoutConfirm()
    {
        UpgradeTestUtil.SetLevel(_service, _root, 1);
        UpgradeTestUtil.SetLevel(_service, _ending, 1);
        _state.Enter(_owner);

        _view.NodeClicks.OnNext(_ending);

        Assert.AreEqual(0, _view.ConfirmShowCount);
        CollectionAssert.AreEqual(new[] { SceneId.Ending }, _sceneLoader.Loaded);
    }

    [Test]
    public void Start_GoesToForest()
    {
        _state.Enter(_owner);

        _view.StartClicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { typeof(ForestState) }, _owner.Requested);
    }

    [Test]
    public void Exit_HidesViewAndStopsListening()
    {
        _wallet.AddWood(10);
        _state.Enter(_owner);
        _state.Exit();

        _view.NodeClicks.OnNext(_root);

        Assert.IsFalse(_view.IsShown);
        Assert.AreEqual(0, _service.GetLevel(_root));
    }

    [Test]
    public void NoEndingConfigured_ClickWorksAsNormalUpgrade()
    {
        UpgradeData _solo = UpgradeTestUtil.CreateUpgrade("solo", 1, 10);
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(null, _solo);
        UpgradeService _soloService = new(_catalog, _wallet);
        UpgradeState _soloState = new(_soloService, _wallet, _catalog, _view, _sceneLoader, _stages, _prestige);
        _wallet.AddWood(10);
        _soloState.Enter(_owner);

        _view.NodeClicks.OnNext(_solo);
        _soloState.Exit();

        Assert.AreEqual(1, _soloService.GetLevel(_solo));
        CollectionAssert.IsEmpty(_sceneLoader.Loaded);
        _soloService.Dispose();
    }
}
