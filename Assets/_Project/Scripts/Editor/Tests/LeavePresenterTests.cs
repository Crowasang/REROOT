using System.Collections.Generic;
using NUnit.Framework;
using R3;
using UnityEngine;

// ESC 메뉴: 내 플레이어가 있고 ESC로 메뉴를 열었을 때만 보이고, 설정은 설정 창을 열며, 나가기는 접속을 끊는다.
public class LeavePresenterTests
{
    private sealed class FakeLeaveView : ILeaveView
    {
        public readonly Subject<Unit> Clicks = new();
        public readonly Subject<Unit> SettingsClicks = new();
        public readonly Subject<Unit> ContinueClicks = new();
        public bool IsVisible;
        public string JoinCode = "unset";

        public Observable<Unit> OnLeaveClicked => Clicks;
        public Observable<Unit> OnSettingsClicked => SettingsClicks;
        public Observable<Unit> OnContinueClicked => ContinueClicks;

        public void SetVisible(bool _isVisible) => IsVisible = _isVisible;

        public void SetJoinCode(string _code) => JoinCode = _code;
    }

    private sealed class FakeConnection : IConnectionService
    {
        public readonly List<string> Calls = new();

        public Observable<Unit> OnConnected => Observable.Never<Unit>();
        public Observable<string> OnDisconnected => Observable.Never<string>();
        public readonly ReactiveProperty<string> Code = new(string.Empty);

        public ReadOnlyReactiveProperty<string> JoinCode => Code;
        public bool IsHost { get; set; }

        public void StartHost() => Calls.Add("host");

        public void StartClient(string _input) => Calls.Add("client");

        public void Shutdown() => Calls.Add("shutdown");
    }

    private sealed class FakeSave : ISaveService
    {
        private readonly List<string> _calls;

        public FakeSave(List<string> _calls)
        {
            this._calls = _calls;
        }

        public Cysharp.Threading.Tasks.UniTask SaveAsync()
        {
            _calls.Add("save");
            return Cysharp.Threading.Tasks.UniTask.CompletedTask;
        }

        public void ResetAll() => _calls.Add("reset");
    }

    private sealed class FakeCursor : ICoopCursor
    {
        public readonly ReactiveProperty<bool> Locked = new(false);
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
        public void CloseWindow(bool _relock) => Locked.Value = _relock;

        public void CloseMenu()
        {
            MenuOpen.Value = false;
            Locked.Value = true;
        }
    }

    private FakeLeaveView _view;
    private FakeSettingsView _settingsView;
    private FakeConnection _connection;
    private FakeCursor _cursor;
    private LocalPlayerRegistry _registry;
    private LeavePresenter _presenter;
    private GameObject _playerObject;
    private CoopPlayer _player;

    [SetUp]
    public void SetUp()
    {
        _view = new FakeLeaveView();
        _settingsView = new FakeSettingsView();
        _connection = new FakeConnection();
        _cursor = new FakeCursor();
        _registry = new LocalPlayerRegistry();
        _playerObject = new GameObject("Player");
        _player = _playerObject.AddComponent<CoopPlayer>();
        _presenter = new LeavePresenter(_view, _settingsView, _connection, _registry, _cursor, new FakeSave(_connection.Calls));
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        Object.DestroyImmediate(_playerObject);
    }

    [Test]
    public void Start_HiddenWithoutPlayer()
    {
        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void PlayerWithMenuClosed_Hidden()
    {
        _registry.Set(_player);

        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void CursorFreedByWindowWithoutMenu_Hidden()
    {
        _registry.Set(_player);
        _cursor.Locked.Value = false;

        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void PlayerWithMenuOpen_Visible()
    {
        _registry.Set(_player);
        _cursor.MenuOpen.Value = true;

        Assert.IsTrue(_view.IsVisible);
    }

    [Test]
    public void PlayerGone_HidesEvenIfMenuOpen()
    {
        _registry.Set(_player);
        _cursor.MenuOpen.Value = true;
        _registry.Clear(_player);

        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void Settings_OpensSettingsWindow()
    {
        _registry.Set(_player);
        _cursor.MenuOpen.Value = true;
        _view.SettingsClicks.OnNext(Unit.Default);

        Assert.IsTrue(_settingsView.IsShown);
    }

    [Test]
    public void Continue_ClosesMenu()
    {
        _registry.Set(_player);
        _cursor.MenuOpen.Value = true;
        _view.ContinueClicks.OnNext(Unit.Default);

        Assert.IsFalse(_cursor.MenuOpen.Value);
        Assert.IsTrue(_cursor.Locked.Value);
        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void Settings_HidesMenuSoOnlySettingsShows()
    {
        _registry.Set(_player);
        _cursor.MenuOpen.Value = true;
        _view.SettingsClicks.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void SettingsClosed_ReturnsToMenu()
    {
        _registry.Set(_player);
        _cursor.MenuOpen.Value = true;
        _view.SettingsClicks.OnNext(Unit.Default);
        _settingsView.Closes.OnNext(Unit.Default);

        Assert.IsTrue(_view.IsVisible);
    }

    [Test]
    public void MenuReopenedAfterEscapeFromSettings_ShowsMenu()
    {
        _registry.Set(_player);
        _cursor.MenuOpen.Value = true;
        _view.SettingsClicks.OnNext(Unit.Default);
        _cursor.MenuOpen.Value = false;
        _cursor.MenuOpen.Value = true;

        Assert.IsTrue(_view.IsVisible);
        Assert.IsFalse(_settingsView.IsShown);
    }

    [Test]
    public void MenuCloses_ClosesSettingsWindow()
    {
        _registry.Set(_player);
        _cursor.MenuOpen.Value = true;
        _view.SettingsClicks.OnNext(Unit.Default);
        _cursor.MenuOpen.Value = false;

        Assert.IsFalse(_settingsView.IsShown);
    }

    [Test]
    public void Click_ShutsDownAndHides()
    {
        _registry.Set(_player);
        _cursor.MenuOpen.Value = true;
        _view.Clicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "shutdown" }, _connection.Calls);
        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void Click_AsHost_SavesBeforeShutdown()
    {
        _connection.IsHost = true;
        _registry.Set(_player);
        _cursor.MenuOpen.Value = true;
        _view.Clicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "save", "shutdown" }, _connection.Calls);
    }

    [Test]
    public void JoinCode_Empty_PassedAsEmpty()
    {
        Assert.AreEqual(string.Empty, _view.JoinCode);
    }

    [Test]
    public void JoinCode_Arrives_PassedToView()
    {
        _connection.Code.Value = "K7Q2XM";

        Assert.AreEqual("K7Q2XM", _view.JoinCode);
    }

    [Test]
    public void JoinCode_Cleared_PassedAsEmpty()
    {
        _connection.Code.Value = "K7Q2XM";
        _connection.Code.Value = string.Empty;

        Assert.AreEqual(string.Empty, _view.JoinCode);
    }
}
