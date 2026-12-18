using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using R3;

// 메인 화면의 협동 접속 창: 누르면 접속 시도, 접속되면 협동 씬이 열릴 때까지 그대로, 끊기면 이유를 보여 준다.
public class ConnectPresenterTests
{
    private sealed class FakeConnectView : IConnectView
    {
        public readonly Subject<Unit> HostClicks = new();
        public readonly Subject<string> JoinClicks = new();
        public readonly Subject<Unit> BackClicks = new();
        public readonly Subject<Unit> NewGameClicks = new();
        public readonly Subject<Unit> NewGameConfirms = new();
        public readonly Subject<Unit> NewGameCancels = new();
        public bool IsShown;
        public string Message;
        public bool? HasSave;
        public bool IsConfirmShown;

        public Observable<Unit> OnHostClicked => HostClicks;
        public Observable<string> OnJoinClicked => JoinClicks;
        public Observable<Unit> OnBackClicked => BackClicks;
        public Observable<Unit> OnNewGameClicked => NewGameClicks;
        public Observable<Unit> OnNewGameConfirmed => NewGameConfirms;
        public Observable<Unit> OnNewGameCancelled => NewGameCancels;

        public void SetHasSave(bool _hasSave) => HasSave = _hasSave;

        public void ShowNewGameConfirm() => IsConfirmShown = true;

        public void HideNewGameConfirm() => IsConfirmShown = false;

        public void ShowMessage(string _english) => Message = _english;

        public void Show() => IsShown = true;

        public void Hide() => IsShown = false;
    }

    // 세이브·접속 호출 순서를 한 줄로 본다.
    private static readonly List<string> Log = new();

    private sealed class FakeStore : ICoopWorldStore
    {
        public bool Progress;

        public CoopWorldData Snapshot => new();
        public bool HasProgress => Progress;

        public void SetSource(Func<CoopWorldData> _source) { }

        public void PullLatest() { }
        public void ClearSource() { }

        public void ResetWorld()
        {
            Progress = false;
            Log.Add("reset");
        }
    }

    private sealed class FakeSave : ISaveService
    {
        public UniTask SaveAsync()
        {
            Log.Add("save");
            return UniTask.CompletedTask;
        }

        public void ResetAll() => Log.Add("resetAll");
    }

    private sealed class FakeConnectionService : IConnectionService
    {
        public readonly Subject<Unit> Connected = new();
        public readonly Subject<string> Disconnected = new();
        public readonly List<string> Calls = Log;

        public Observable<Unit> OnConnected => Connected;
        public Observable<string> OnDisconnected => Disconnected;
        public ReadOnlyReactiveProperty<string> JoinCode { get; } = new ReactiveProperty<string>(string.Empty);
        public bool IsHost { get; set; }

        public void StartHost() => Calls.Add("host");

        public void StartClient(string _input) => Calls.Add("client:" + _input);

        public void Shutdown() => Calls.Add("shutdown");
    }

    private FakeConnectView _view;
    private FakeConnectionService _connection;
    private sealed class FakeSession : ICoopSession
    {
        public string Pending = string.Empty;

        public string TakePendingMessage()
        {
            string _message = Pending;
            Pending = string.Empty;
            return _message;
        }
    }

    private FakeSession _session;
    private FakeStore _store;
    private ConnectPresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        Log.Clear();
        _view = new FakeConnectView();
        _connection = new FakeConnectionService();
        _session = new FakeSession();
        _store = new FakeStore();
        _presenter = new ConnectPresenter(_view, _connection, _session, _store, new FakeSave(), new LearnedControls());
        _presenter.Start();
    }

    // 세이브가 있는 채로 다시 시작한다.
    private void RestartWithSave()
    {
        _presenter.Dispose();
        _view = new FakeConnectView();
        _store.Progress = true;
        _presenter = new ConnectPresenter(_view, _connection, _session, _store, new FakeSave(), new LearnedControls());
        _presenter.Start();
    }

    // 협동 씬에서 돌아온 상황처럼 맡겨 둔 이유를 넣고 다시 시작한다.
    private void RestartWithPending(string _pending)
    {
        _presenter.Dispose();
        _view = new FakeConnectView();
        _session.Pending = _pending;
        _presenter = new ConnectPresenter(_view, _connection, _session, _store, new FakeSave(), new LearnedControls());
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
    }

    [Test]
    public void Start_HidesPanel()
    {
        Assert.IsFalse(_view.IsShown);
    }

    [Test]
    public void Start_WithPendingReason_ShowsPanelWithReason()
    {
        RestartWithPending(CoopDisconnectReason.HOST_LEFT);

        Assert.IsTrue(_view.IsShown);
        Assert.AreEqual("Host left", _view.Message);
    }

    [Test]
    public void Back_StopsConnectingAndHidesPanel()
    {
        _view.Show();
        _view.BackClicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "shutdown" }, _connection.Calls);
        Assert.IsFalse(_view.IsShown);
    }

    [Test]
    public void Host_StartsHostAndShowsConnecting()
    {
        _view.HostClicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "host" }, _connection.Calls);
        Assert.AreEqual("Connecting...", _view.Message);
    }

    [Test]
    public void Join_PassesTypedCode()
    {
        _view.JoinClicks.OnNext("ab12cd");

        CollectionAssert.AreEqual(new[] { "client:ab12cd" }, _connection.Calls);
        Assert.AreEqual("Connecting...", _view.Message);
    }

    [Test]
    public void Connected_KeepsConnectingUntilCoopSceneOpens()
    {
        _view.Show();
        _view.HostClicks.OnNext(Unit.Default);
        _connection.Connected.OnNext(Unit.Default);

        Assert.IsTrue(_view.IsShown);
        Assert.AreEqual("Connecting...", _view.Message);
    }

    [Test]
    public void Disconnected_ShowsPanelWithReason()
    {
        _connection.Connected.OnNext(Unit.Default);
        _connection.Disconnected.OnNext("Server is full");

        Assert.IsTrue(_view.IsShown);
        Assert.AreEqual("Server is full", _view.Message);
    }

    [Test]
    public void Host_ThenImmediateFailure_ReplacesConnectingMessage()
    {
        _view.HostClicks.OnNext(Unit.Default);
        _connection.Disconnected.OnNext(CoopDisconnectReason.CONNECT_FAILED);

        Assert.IsTrue(_view.IsShown);
        Assert.AreEqual("Could not connect", _view.Message);
    }

    [Test]
    public void Start_WithSave_ShowsContinueAndNewGame()
    {
        RestartWithSave();

        Assert.AreEqual(true, _view.HasSave);
        Assert.IsFalse(_view.IsConfirmShown);
    }

    [Test]
    public void Start_WithoutSave_ShowsHostOnly()
    {
        Assert.AreEqual(false, _view.HasSave);
    }

    [Test]
    public void NewGame_ShowsConfirm_DoesNotHost()
    {
        RestartWithSave();
        _view.NewGameClicks.OnNext(Unit.Default);

        Assert.IsTrue(_view.IsConfirmShown);
        CollectionAssert.IsEmpty(Log);
    }

    [Test]
    public void NewGameStart_ResetsSavesAndHosts()
    {
        RestartWithSave();
        _view.NewGameClicks.OnNext(Unit.Default);
        _view.NewGameConfirms.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "reset", "save", "host" }, Log);
        Assert.IsFalse(_view.IsConfirmShown);
        Assert.AreEqual("Connecting...", _view.Message);
    }

    [Test]
    public void NewGameCancel_KeepsSave()
    {
        RestartWithSave();
        _view.NewGameClicks.OnNext(Unit.Default);
        _view.NewGameCancels.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsConfirmShown);
        Assert.IsTrue(_store.Progress);
        CollectionAssert.IsEmpty(Log);
    }

    [Test]
    public void NewGameStart_Twice_HostsOnce()
    {
        RestartWithSave();
        _view.NewGameConfirms.OnNext(Unit.Default);
        _view.NewGameConfirms.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "reset", "save", "host" }, Log);
    }

    [Test]
    public void Continue_HostsWithoutReset()
    {
        RestartWithSave();
        _view.HostClicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "host" }, Log);
        Assert.IsTrue(_store.Progress);
    }
}
