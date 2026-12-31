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

        public bool AreAllTabsShown;

        public void SetAllTabsShown(bool _isShown) => AreAllTabsShown = _isShown;

        public int MoneyDraws;

        public void SetMoney(long _money)
        {
            Money = _money;
            MoneyDraws++;
        }

        public void SetSeeds(int _seeds) => Seeds = _seeds;

        public (long felled, long goal)? Progress;

        public void SetForestProgress(long _felled, long _goal) => Progress = (_felled, _goal);

        public void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, long _nextCost, bool _canAfford) => Nodes[_upgrade] = (_state, _level, _nextCost, _canAfford);

        public void PlayPurchased(UpgradeData _upgrade) => Effects.Add("bought " + _upgrade.Id);

        public void PlayRejected(UpgradeData _upgrade) => Effects.Add("rejected " + _upgrade.Id);

    }

    // 숲 지도 창: M 입력만 쓴다.
    private sealed class FakeMapView : IForestMapView
    {
        public readonly Subject<Unit> Toggle = new();

        public Observable<Unit> OnToggleRequested => Toggle;
        public Observable<Unit> OnCancelRequested => Observable.Empty<Unit>();
        public Observable<int> OnZoomRequested => Observable.Empty<int>();
        public void Show() { }
        public void Hide() { }
        public void SetMap(Texture2D _map) { }
        public void SetView(Rect _view) { }
        public void SetStats(float _felledPercent, int _treesLeft) { }
        public void SetMarkers(Vector2 _grinder, Vector2 _worldTree, Vector2 _me, float _meYaw, IReadOnlyList<Vector2> _others, IReadOnlyList<Vector2> _relics) { }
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
        public readonly ReactiveProperty<bool> WindowsBlocked = new(false);
        public ReadOnlyReactiveProperty<bool> AreWindowsBlocked => WindowsBlocked;
        public void SetWindowsBlocked(bool _isBlocked) => WindowsBlocked.Value = _isBlocked;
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
    private FakeMapView _mapView;
    private FakeTeamUpgrades _team;
    private FakeTeamMoney _money;
    private FakeCursor _cursor;
    private LocalPlayerRegistry _registry;
    private GameObject _playerObject;
    private CoopPlayer _player;
    private CoopUpgradePresenter _presenter;
    private FakeRelics _relics;
    private FakeCoopRun _run;
    private CoopSettings _settings;
    private UpgradeData _seedUpgrade;

    [SetUp]
    public void SetUp()
    {
        _bag = UpgradeTestUtil.CreateUpgrade("bag", 3, 10);
        _bag2 = UpgradeTestUtil.CreateUpgrade("bag2", 3, 50, _bag);
        _seedUpgrade = UpgradeTestUtil.CreateUpgrade("seedThrow", 2, 1);
        UpgradeTestUtil.SetCurrency(_seedUpgrade, UpgradeCurrency.Seed);
        _catalog = UpgradeTestUtil.CreateCatalog(null, _bag, _bag2, _seedUpgrade);
        _relics = new FakeRelics();
        _run = new FakeCoopRun();
        _settings = ScriptableObject.CreateInstance<CoopSettings>();
        _wallet = new Wallet();
        _upgrades = new UpgradeService(_catalog, _wallet);
        _view = new FakeView();
        _mapView = new FakeMapView();
        _team = new FakeTeamUpgrades();
        _money = new FakeTeamMoney();
        _cursor = new FakeCursor();
        _registry = new LocalPlayerRegistry();
        _playerObject = new GameObject("Player");
        _player = _playerObject.AddComponent<CoopPlayer>();
        _presenter = new CoopUpgradePresenter(_view, _mapView, _upgrades, _catalog, _money, _team, _registry, _cursor, _relics, _run, _settings);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        _upgrades.Dispose();
        _wallet.Dispose();
        Object.DestroyImmediate(_playerObject);
        Object.DestroyImmediate(_settings);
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

    // 로딩 화면 뒤에서 한 번 그려 둔다. 처음 Tab을 누를 때 카드를 한꺼번에 만드느라 끊기지 않게 한다.
    [Test]
    public void Warm_DrawsEveryTabOnce_ThenHides_WithoutTouchingCursor()
    {
        FakeFrameProvider _frames = new();
        FrameProvider _original = ObservableSystem.DefaultFrameProvider;
        ObservableSystem.DefaultFrameProvider = _frames;
        try
        {
            _registry.Set(_player);
            _presenter.Warm(Vector3.zero, Vector3.forward);

            Assert.IsTrue(_view.IsVisible);
            Assert.IsTrue(_view.AreAllTabsShown);
            Assert.IsTrue(_view.Nodes.ContainsKey(_bag));
            Assert.IsTrue(_cursor.Locked.Value);

            _frames.Advance(4);

            Assert.IsFalse(_view.IsVisible);
            Assert.IsFalse(_view.AreAllTabsShown);
        }
        finally
        {
            ObservableSystem.DefaultFrameProvider = _original;
        }
    }

    [Test]
    public void Warm_OpenedMeanwhile_StaysOpen()
    {
        FakeFrameProvider _frames = new();
        FrameProvider _original = ObservableSystem.DefaultFrameProvider;
        ObservableSystem.DefaultFrameProvider = _frames;
        try
        {
            _registry.Set(_player);
            _presenter.Warm(Vector3.zero, Vector3.forward);
            _view.Toggle.OnNext(Unit.Default);

            _frames.Advance(4);

            Assert.IsTrue(_view.IsVisible);
            Assert.IsFalse(_view.AreAllTabsShown);
        }
        finally
        {
            ObservableSystem.DefaultFrameProvider = _original;
        }
    }

    // 키 설정에서 새 키로 Tab을 누를 수 있어야 한다.
    [Test]
    public void MenuOpen_TabDoesNotOpen()
    {
        _cursor.MenuOpen.Value = true;

        Open();

        Assert.IsFalse(_view.IsVisible);
        Assert.IsTrue(_cursor.Locked.Value);
    }

    [Test]
    public void WindowsBlocked_TabDoesNotOpen()
    {
        _cursor.WindowsBlocked.Value = true;

        Open();

        Assert.IsFalse(_view.IsVisible);
        Assert.IsTrue(_cursor.Locked.Value);
    }

    [Test]
    public void WindowsBlocked_WhileOpen_ClosesAndRelocks()
    {
        Open();

        _cursor.WindowsBlocked.Value = true;

        Assert.IsFalse(_view.IsVisible);
        Assert.IsTrue(_cursor.Locked.Value);
    }

    // 강화창과 지도는 하나만 켜진다. M을 누르면 강화창은 조용히 닫히고(커서는 지도가 쓴다) 다시 Tab으로 열 수 있다.
    [Test]
    public void MapToggle_WhileOpen_HidesWithoutTouchingCursor()
    {
        Open();

        _mapView.Toggle.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsVisible);
        Assert.IsFalse(_cursor.Locked.Value);
        _view.Toggle.OnNext(Unit.Default);
        Assert.IsTrue(_view.IsVisible);
    }

    [Test]
    public void MapToggle_WhileClosed_StaysClosed()
    {
        _registry.Set(_player);

        _mapView.Toggle.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void Refresh_RelicGate_LockedUntilFound()
    {
        UpgradeTestUtil.SetRequiredRelics(_seedUpgrade, 2);
        _money.SeedValue.Value = 100;
        _relics.FoundValue.Value = 1;
        Open();

        Assert.AreEqual(UpgradeNodeState.NeedsRelics, _view.Nodes[_seedUpgrade].state);

        _relics.FoundValue.Value = 2;

        Assert.AreNotEqual(UpgradeNodeState.NeedsRelics, _view.Nodes[_seedUpgrade].state);
    }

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

    // 세계수까지 베어야 끝나므로 전체는 숲 나무 수(999,999)가 아니라 목표(1,000,000)다.
    [Test]
    public void Open_SetsProgressAgainstTreeGoal()
    {
        _run.TreesFelledValue.Value = 250;

        Open();

        Assert.AreEqual((250L, (long)_settings.TreeGoal), _view.Progress);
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
    public void MoneyChangingFast_WhileOpen_DoesNotRedrawEveryTime()
    {
        // 분쇄기가 갈 때는 팀 골드가 1초에 30번 바뀐다. 바뀔 때마다 카드를 모두 다시 그리면 느려진다.
        Open();
        int _drawsAfterOpen = _view.MoneyDraws;

        for (int _gold = 1; _gold <= 30; _gold++)
        {
            _money.Value.Value = _gold;
        }

        Assert.AreEqual(1, _view.MoneyDraws - _drawsAfterOpen);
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
