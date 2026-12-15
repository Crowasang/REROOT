using System.Collections.Generic;
using NUnit.Framework;
using R3;
using UnityEngine;

// REROOT 화면: 판 상태가 Rerooting이면 모두에게 열리고(커서 풀기), 씨앗 강화만 씨앗으로 그리고, Start는 호스트에게만.
public class RerootPresenterTests
{
    private sealed class FakeTeamUpgrades : ITeamUpgrades
    {
        public readonly Subject<UpgradePurchaseResult> Results = new();
        public readonly List<UpgradeData> Requests = new();

        public Observable<UpgradePurchaseResult> OnPurchaseResult => Results;

        public void RequestPurchase(UpgradeData _upgrade) => Requests.Add(_upgrade);
    }

    private sealed class FakeTeamMoney : ITeamMoney
    {
        public readonly ReactiveProperty<long> MoneyValue = new(0);
        public readonly ReactiveProperty<int> SeedValue = new(0);

        public ReadOnlyReactiveProperty<long> Money => MoneyValue;
        public ReadOnlyReactiveProperty<int> Seeds => SeedValue;
    }

    private sealed class FakeCursor : ICoopCursor
    {
        public readonly ReactiveProperty<bool> Locked = new(true);
        public readonly ReactiveProperty<bool> MenuOpen = new(false);
        // REROOT 화면은 스스로 닫을 수 없는 창이라 OpenFixedWindow로 연다(ESC 메뉴가 그 위에서 열려야 함).
        public int OpenCount;
        public int NormalOpenCount;
        public readonly List<bool> Closes = new();

        public ReadOnlyReactiveProperty<bool> IsLocked => Locked;
        public ReadOnlyReactiveProperty<bool> IsMenuOpen => MenuOpen;

        public void OpenWindow() => NormalOpenCount++;

        public void OpenFixedWindow() => OpenCount++;

        public Observable<Unit> OnBlockedEscape => Observable.Empty<Unit>();
        public void SetMenuBlocked(bool _isBlocked) { }
        public void CloseWindow(bool _relock) => Closes.Add(_relock);

        public void CloseMenu() => MenuOpen.Value = false;
    }

    private UpgradeData _seedUpgrade;
    private UpgradeData _woodUpgrade;
    private UpgradeCatalog _catalog;
    private Wallet _wallet;
    private UpgradeService _upgrades;
    private FakeRerootView _view;
    private FakeCoopRun _run;
    private FakeTeamUpgrades _team;
    private FakeTeamMoney _money;
    private FakeCursor _cursor;
    private LocalPlayerRegistry _registry;
    private GameObject _playerObject;
    private CoopPlayer _player;
    private RerootPresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _seedUpgrade = UpgradeTestUtil.CreateUpgrade("axeThrow", 2, 2);
        UpgradeTestUtil.SetCurrency(_seedUpgrade, UpgradeCurrency.Seed);
        _woodUpgrade = UpgradeTestUtil.CreateUpgrade("edge", 4, 10);
        _catalog = UpgradeTestUtil.CreateCatalog(null, _woodUpgrade, _seedUpgrade);
        _wallet = new Wallet();
        _upgrades = new UpgradeService(_catalog, _wallet);
        _view = new FakeRerootView();
        _run = new FakeCoopRun();
        _team = new FakeTeamUpgrades();
        _money = new FakeTeamMoney();
        _cursor = new FakeCursor();
        _registry = new LocalPlayerRegistry();
        _playerObject = new GameObject("Player");
        _player = _playerObject.AddComponent<CoopPlayer>();
        _registry.Set(_player);
        _presenter = new RerootPresenter(_view, _run, _upgrades, _catalog, _money, _team, _cursor, _registry);
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        _upgrades.Dispose();
        _wallet.Dispose();
        Object.DestroyImmediate(_playerObject);
        Object.DestroyImmediate(_seedUpgrade);
        Object.DestroyImmediate(_woodUpgrade);
        Object.DestroyImmediate(_catalog);
    }

    [Test]
    public void Start_Playing_Hidden()
    {
        _presenter.Start();

        Assert.IsFalse(_view.IsVisible);
        Assert.AreEqual(0, _cursor.OpenCount);
    }

    [Test]
    public void Rerooting_ShowsPanelAndOpensCursorWindow()
    {
        _presenter.Start();

        _run.StateValue.Value = CoopRunState.Rerooting;

        Assert.AreEqual(1, _view.ShowCount);
        Assert.AreEqual(1, _cursor.OpenCount);
        Assert.AreEqual(0, _cursor.NormalOpenCount);
    }

    [Test]
    public void Playing_HidesPanelAndRelocks()
    {
        _presenter.Start();
        _run.StateValue.Value = CoopRunState.Rerooting;

        _run.StateValue.Value = CoopRunState.Playing;

        Assert.IsFalse(_view.IsVisible);
        CollectionAssert.AreEqual(new[] { true }, _cursor.Closes);
    }

    [Test]
    public void Refresh_OnlySeedUpgrades_UsesSeedBalance()
    {
        _money.SeedValue.Value = 3;
        _money.MoneyValue.Value = 1000;
        _presenter.Start();

        _run.StateValue.Value = CoopRunState.Rerooting;

        Assert.AreEqual(3, _view.Seeds);
        Assert.AreEqual(UpgradeNodeState.Affordable, _view.Nodes[_seedUpgrade].state);
        Assert.IsFalse(_view.Nodes.ContainsKey(_woodUpgrade));
    }

    [Test]
    public void SeedChange_WhileShown_Redraws()
    {
        _presenter.Start();
        _run.StateValue.Value = CoopRunState.Rerooting;
        Assert.AreEqual(UpgradeNodeState.TooExpensive, _view.Nodes[_seedUpgrade].state);

        _money.SeedValue.Value = 5;

        Assert.AreEqual(UpgradeNodeState.Affordable, _view.Nodes[_seedUpgrade].state);
    }

    [Test]
    public void NodeClicked_RequestsTeamPurchase()
    {
        _presenter.Start();
        _run.StateValue.Value = CoopRunState.Rerooting;

        _view.Click.OnNext(_seedUpgrade);

        CollectionAssert.AreEqual(new[] { _seedUpgrade }, _team.Requests);
    }

    [Test]
    public void StartClicked_CallsRequestStartRun()
    {
        _presenter.Start();
        _run.StateValue.Value = CoopRunState.Rerooting;

        _view.StartClick.OnNext(Unit.Default);

        Assert.AreEqual(1, _run.StartRequests);
    }

    [Test]
    public void HostControls_FollowRunIsHost()
    {
        _run.IsHostValue = false;
        _presenter.Start();

        _run.StateValue.Value = CoopRunState.Rerooting;

        Assert.AreEqual(false, _view.IsHost);
    }

    [Test]
    public void ShowsSeedsGainedAndPrestige()
    {
        _run.LastSeedsValue.Value = 7;
        _run.PrestigeValue.Value = 2;
        _presenter.Start();

        _run.StateValue.Value = CoopRunState.Rerooting;

        Assert.AreEqual(7, _view.SeedsGained);
        Assert.AreEqual(2, _view.Prestige);
    }

    [Test]
    public void JoinDuringRerooting_ShowsPanelOnStart()
    {
        _run.StateValue.Value = CoopRunState.Rerooting;

        _presenter.Start();

        Assert.AreEqual(1, _view.ShowCount);
        Assert.AreEqual(1, _cursor.OpenCount);
    }

    [Test]
    public void PlayerGone_HidesWithoutRelock()
    {
        _presenter.Start();
        _run.StateValue.Value = CoopRunState.Rerooting;

        _registry.Clear(_player);

        Assert.IsFalse(_view.IsVisible);
        CollectionAssert.AreEqual(new[] { false }, _cursor.Closes);
    }

    [Test]
    public void PurchaseResult_PlaysEffect()
    {
        _presenter.Start();

        _team.Results.OnNext(new UpgradePurchaseResult(_seedUpgrade, true));

        CollectionAssert.AreEqual(new[] { "bought axeThrow" }, _view.Effects);
    }
}
