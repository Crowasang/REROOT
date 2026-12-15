using System.Collections.Generic;
using NUnit.Framework;
using R3;
using UnityEngine;

// 협동 강화창: Tab으로 여닫고, 열리면 커서를 풀고, 노드를 누르면 팀 강화 구매를 요청한다.
public class CoopUpgradePresenterTests
{
    private sealed class FakeView : ICoopUpgradeView
    {
        public readonly Subject<Unit> Toggle = new();
        public readonly Subject<Unit> Close = new();
        public readonly Subject<Unit> Cancel = new();
        public readonly Subject<UpgradeData> Click = new();
        public readonly Dictionary<UpgradeData, (UpgradeNodeState state, int level, long cost, bool canAfford)> Nodes = new();
        public readonly List<string> Effects = new();
        public bool IsVisible;
        public long Money = -1;
        public int Seeds = -1;

        public Observable<Unit> OnToggleRequested => Toggle;
        public Observable<Unit> OnCloseRequested => Close;
        public Observable<Unit> OnCancelRequested => Cancel;
        public Observable<UpgradeData> OnNodeClicked => Click;

        public void Show() => IsVisible = true;

        public void Hide() => IsVisible = false;

        public void SetMoney(long _money) => Money = _money;
        public void SetSeeds(int _seeds) => Seeds = _seeds;

        public (long felled, long goal)? Progress;

        public void SetForestProgress(long _felled, long _goal) => Progress = (_felled, _goal);

        public void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, long _nextCost, bool _canAfford) => Nodes[_upgrade] = (_state, _level, _nextCost, _canAfford);

        public void PlayPurchased(UpgradeData _upgrade) => Effects.Add("bought " + _upgrade.Id);

        public void PlayRejected(UpgradeData _upgrade) => Effects.Add("rejected " + _upgrade.Id);

        public readonly Subject<Unit> RerootConfirm = new();
        public (long cost, int seeds, bool canAfford, bool isHost, bool isFinal)? Reroot;

        public Observable<Unit> OnRerootConfirmed => RerootConfirm;

        public void SetReroot(long _cost, int _seeds, bool _canAfford, bool _isHost, bool _isFinalForest) => Reroot = (_cost, _seeds, _canAfford, _isHost, _isFinalForest);
    }

    private sealed class FakeTeamUpgrades : ITeamUpgrades
    {
        public readonly Subject<UpgradePurchaseResult> Results = new();
        public readonly List<UpgradeData> Requests = new();

        public Observable<UpgradePurchaseResult> OnPurchaseResult => Results;

        public void RequestPurchase(UpgradeData _upgrade) => Requests.Add(_upgrade);
    }

    private sealed class FakeTeamMoney : ITeamMoney
    {
        public readonly ReactiveProperty<long> Value = new(0);

        public ReadOnlyReactiveProperty<long> Money => Value;

        public readonly ReactiveProperty<int> SeedValue = new(0);

        public ReadOnlyReactiveProperty<int> Seeds => SeedValue;
    }

    private sealed class FakeCursor : ICoopCursor
    {
        public readonly ReactiveProperty<bool> Locked = new(true);

        public readonly ReactiveProperty<bool> MenuOpen = new(false);

        public ReadOnlyReactiveProperty<bool> IsLocked => Locked;

        public ReadOnlyReactiveProperty<bool> IsMenuOpen => MenuOpen;

        public void OpenWindow() => Locked.Value = false;

        public void OpenFixedWindow() => Locked.Value = false;

        public Observable<Unit> OnBlockedEscape => Observable.Empty<Unit>();
        public void SetMenuBlocked(bool _isBlocked) { }
        public void CloseWindow(bool _relock)
        {
            if (_relock)
            {
                Locked.Value = true;
            }
        }

        public void CloseMenu() => MenuOpen.Value = false;
    }

    private UpgradeData _bag;
    private UpgradeData _bag2;
    private UpgradeCatalog _catalog;
    private Wallet _wallet;
    private UpgradeService _upgrades;
    private FakeView _view;
    private FakeTeamUpgrades _team;
    private FakeTeamMoney _money;
    private FakeCursor _cursor;
    private LocalPlayerRegistry _registry;
    private GameObject _playerObject;
    private CoopPlayer _player;
    private CoopUpgradePresenter _presenter;
    private FakeCoopRun _run;
    private FakeForest _forest;
    private UpgradeData _seedUpgrade;

    [SetUp]
    public void SetUp()
    {
        _bag = UpgradeTestUtil.CreateUpgrade("bag", 3, 10);
        _bag2 = UpgradeTestUtil.CreateUpgrade("bag2", 3, 50, _bag);
        _seedUpgrade = UpgradeTestUtil.CreateUpgrade("seedThrow", 2, 1);
        UpgradeTestUtil.SetCurrency(_seedUpgrade, UpgradeCurrency.Seed);
        _catalog = UpgradeTestUtil.CreateCatalog(null, _bag, _bag2, _seedUpgrade);
        _run = new FakeCoopRun();
        _forest = new FakeForest();
        _wallet = new Wallet();
        _upgrades = new UpgradeService(_catalog, _wallet);
        _view = new FakeView();
        _team = new FakeTeamUpgrades();
        _money = new FakeTeamMoney();
        _cursor = new FakeCursor();
        _registry = new LocalPlayerRegistry();
        _playerObject = new GameObject("Player");
        _player = _playerObject.AddComponent<CoopPlayer>();
        _presenter = new CoopUpgradePresenter(_view, _upgrades, _catalog, _money, _team, _registry, _cursor, _run, _forest);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        _upgrades.Dispose();
        _wallet.Dispose();
        Object.DestroyImmediate(_playerObject);
        Object.DestroyImmediate(_bag);
        Object.DestroyImmediate(_bag2);
        Object.DestroyImmediate(_seedUpgrade);
        Object.DestroyImmediate(_catalog);
    }

    private void Open()
    {
        _registry.Set(_player);
        _view.Toggle.OnNext(Unit.Default);
    }

    // 씨앗 강화도 Tab 창 씨앗 탭에 보여 준다(살 수 있는지는 팀 씨앗으로 본다).
    [Test]
    public void Refresh_ShowsSeedUpgradesAgainstTeamSeeds()
    {
        _money.SeedValue.Value = 1;

        Open();

        Assert.AreEqual(UpgradeNodeState.Affordable, _view.Nodes[_seedUpgrade].state);
        Assert.IsTrue(_view.Nodes[_seedUpgrade].canAfford);
    }

    [Test]
    public void SeedsChange_RefreshesOpenWindow()
    {
        Open();
        Assert.AreEqual(UpgradeNodeState.TooExpensive, _view.Nodes[_seedUpgrade].state);

        _money.SeedValue.Value = 1;

        Assert.AreEqual(UpgradeNodeState.Affordable, _view.Nodes[_seedUpgrade].state);
    }

    [Test]
    public void Refresh_WoodCanAffordUsesTeamMoney()
    {
        _money.SeedValue.Value = 100;

        Open();

        Assert.IsFalse(_view.Nodes[_bag].canAfford);
    }

    [Test]
    public void Open_ShowsTeamSeeds()
    {
        _money.SeedValue.Value = 7;

        Open();

        Assert.AreEqual(7, _view.Seeds);
    }

    [Test]
    public void Open_SetsForestProgress()
    {
        _forest.TreeCountValue = 1000;
        _forest.FelledCountValue = 250;

        Open();

        Assert.AreEqual((250L, 1000L), _view.Progress);
    }

    [Test]
    public void Refresh_SetsRerootFromRun()
    {
        _run.CostValue.Value = 500;
        _run.SeedsPreviewValue.Value = 3;
        _run.IsHostValue = true;
        _money.Value.Value = 600;

        Open();

        Assert.AreEqual((500L, 3, true, true, false), _view.Reroot);
    }

    [Test]
    public void Refresh_NotEnoughMoney_CannotAffordReroot()
    {
        _run.CostValue.Value = 500;
        _run.IsHostValue = false;
        _money.Value.Value = 100;

        Open();

        Assert.AreEqual((500L, 0, false, false, false), _view.Reroot);
    }

    [Test]
    public void RerootConfirmed_CallsRequestReroot()
    {
        Open();

        _view.RerootConfirm.OnNext(Unit.Default);

        Assert.AreEqual(1, _run.RerootRequests);
    }

    [Test]
    public void RerootCostChange_RefreshesWhenOpen()
    {
        Open();

        _run.CostValue.Value = 900;
        _run.SeedsPreviewValue.Value = 4;

        Assert.AreEqual(900, _view.Reroot.Value.cost);
        Assert.AreEqual(4, _view.Reroot.Value.seeds);
    }

    [Test]
    public void Refresh_FinalForest_CannotRerootAndShowsFinal()
    {
        _run.CostValue.Value = 500;
        _run.FinalForestValue.Value = true;
        _money.Value.Value = 600;

        Open();

        Assert.AreEqual((500L, 0, false, true, true), _view.Reroot);
    }

    [Test]
    public void FinalForestChange_RefreshesWhenOpen()
    {
        Open();

        _run.FinalForestValue.Value = true;

        Assert.IsTrue(_view.Reroot.Value.isFinal);
    }

    [Test]
    public void Rerooting_ClosesPanel()
    {
        Open();

        _run.StateValue.Value = CoopRunState.Rerooting;

        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void Start_Hidden()
    {
        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void Toggle_WithoutPlayer_StaysClosed()
    {
        _view.Toggle.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void Toggle_OpensAndUnlocksCursor_ThenClosesAndLocks()
    {
        _registry.Set(_player);

        _view.Toggle.OnNext(Unit.Default);
        Assert.IsTrue(_view.IsVisible);
        Assert.IsFalse(_cursor.Locked.Value);

        _view.Toggle.OnNext(Unit.Default);
        Assert.IsFalse(_view.IsVisible);
        Assert.IsTrue(_cursor.Locked.Value);
    }

    [Test]
    public void CloseButton_ClosesAndLocksCursor()
    {
        _registry.Set(_player);
        _view.Toggle.OnNext(Unit.Default);

        _view.Close.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsVisible);
        Assert.IsTrue(_cursor.Locked.Value);
    }

    [Test]
    public void Cancel_ClosesAndRelocksCursor()
    {
        _registry.Set(_player);
        _view.Toggle.OnNext(Unit.Default);

        _view.Cancel.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsVisible);
        Assert.IsTrue(_cursor.Locked.Value);
    }

    [Test]
    public void PlayerGone_ClosesPanel()
    {
        _registry.Set(_player);
        _view.Toggle.OnNext(Unit.Default);

        _registry.Clear(_player);

        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void Open_DrawsNodesWithTeamMoney()
    {
        _money.Value.Value = 10;
        _registry.Set(_player);

        _view.Toggle.OnNext(Unit.Default);

        Assert.AreEqual(10, _view.Money);
        Assert.AreEqual(UpgradeNodeState.Affordable, _view.Nodes[_bag].state);
        Assert.AreEqual(10, _view.Nodes[_bag].cost);
        Assert.AreEqual(UpgradeNodeState.Hidden, _view.Nodes[_bag2].state);
    }

    [Test]
    public void MoneyChange_WhileOpen_RedrawsAffordability()
    {
        _registry.Set(_player);
        _view.Toggle.OnNext(Unit.Default);
        Assert.AreEqual(UpgradeNodeState.TooExpensive, _view.Nodes[_bag].state);

        _money.Value.Value = 10;

        Assert.AreEqual(UpgradeNodeState.Affordable, _view.Nodes[_bag].state);
    }

    [Test]
    public void LevelChange_WhileOpen_Redraws()
    {
        _registry.Set(_player);
        _view.Toggle.OnNext(Unit.Default);

        UpgradeTestUtil.SetLevel(_upgrades, _bag, 1);

        // 한 번 산 카드도 다 사기 전엔 다시 살 수 있는 카드로 보인다(돈 0이라 비쌈).
        Assert.AreEqual(UpgradeNodeState.TooExpensive, _view.Nodes[_bag].state);
        Assert.AreEqual(1, _view.Nodes[_bag].level);
        Assert.AreNotEqual(UpgradeNodeState.Hidden, _view.Nodes[_bag2].state);
    }

    [Test]
    public void NodeClick_RequestsTeamPurchase()
    {
        _registry.Set(_player);
        _view.Toggle.OnNext(Unit.Default);

        _view.Click.OnNext(_bag);

        CollectionAssert.AreEqual(new[] { _bag }, _team.Requests);
    }

    [Test]
    public void PurchaseResult_PlaysEffect()
    {
        _team.Results.OnNext(new UpgradePurchaseResult(_bag, true));
        _team.Results.OnNext(new UpgradePurchaseResult(_bag2, false));

        CollectionAssert.AreEqual(new[] { "bought bag", "rejected bag2" }, _view.Effects);
    }
}
