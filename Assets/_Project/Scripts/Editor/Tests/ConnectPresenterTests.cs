using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using R3;
using UnityEngine;
using Object = UnityEngine.Object;

// 메인 화면의 이어하기·처음부터·참가하기: 누르면 접속 시도, 접속되면 협동 씬이 열릴 때까지 그대로, 끊기면 이유를 보여 준다.
public class ConnectPresenterTests
{
    private enum Window
    {
        None,
        Join,
        Status,
        Confirm,
    }

    private sealed class FakeConnectView : IConnectView
    {
        public readonly Subject<string> JoinClicks = new();
        public readonly Subject<Unit> BackClicks = new();
        public readonly Subject<Unit> NewGameConfirms = new();
        public readonly Subject<Unit> NewGameCancels = new();
        public Window Shown = Window.Status;
        public string Message;

        public Observable<string> OnJoinClicked => JoinClicks;
        public Observable<Unit> OnBackClicked => BackClicks;
        public Observable<Unit> OnNewGameConfirmed => NewGameConfirms;
        public Observable<Unit> OnNewGameCancelled => NewGameCancels;

        public void ShowJoin() => Shown = Window.Join;

        public void ShowStatus() => Shown = Window.Status;

        public void ShowNewGameConfirm() => Shown = Window.Confirm;

        public void ShowMessage(string _english) => Message = _english;

        public void Hide() => Shown = Window.None;
    }

    // 세이브·접속 호출 순서를 한 줄로 본다.
    private static readonly List<string> Log = new();

    private sealed class FakeStore : ICoopWorldStore
    {
        public bool Progress;

        public CoopWorldData Snapshot => Progress ? new CoopWorldData { Money = 77 } : new CoopWorldData();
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

    private FakeTitleView _title;
    private FakeSession _session;
    private FakeStore _store;
    private CoopSettings _settings;
    private ConnectPresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _connection = new FakeConnectionService();
        _session = new FakeSession();
        _store = new FakeStore();
        _settings = ScriptableObject.CreateInstance<CoopSettings>();
        Begin();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        Object.DestroyImmediate(_settings);
    }

    private void Begin()
    {
        _presenter?.Dispose();
        Log.Clear();
        _title = new FakeTitleView();
        _view = new FakeConnectView();
        _presenter = new ConnectPresenter(_title, _view, _connection, _session, _store, new FakeSave(), new LearnedControls(), _settings);
        _presenter.Start();
    }

    private void BeginWithSave()
    {
        _store.Progress = true;
        Begin();
    }

    [Test]
    public void Start_HidesWindow_AndHidesContinueWithoutSave()
    {
        Assert.AreEqual(Window.None, _view.Shown);
        Assert.AreEqual(1, _title.SaveCount);
        Assert.IsNull(_title.Save);
    }

    [Test]
    public void Start_WithSave_ShowsItsSummary()
    {
        BeginWithSave();

        Assert.AreEqual(77, _title.Save.Money);
        Assert.AreEqual(_settings.TreeGoal, _title.Save.Goal);
    }

    [Test]
    public void Start_WithPendingReason_ShowsReason()
    {
        _session.Pending = CoopDisconnectReason.HOST_LEFT;
        Begin();

        Assert.AreEqual(Window.Status, _view.Shown);
        Assert.AreEqual("Host left", _view.Message);
    }

    [Test]
    public void Continue_HostsWithoutReset()
    {
        BeginWithSave();
        _title.ContinueClicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "host" }, Log);
        Assert.IsTrue(_store.Progress);
        Assert.AreEqual(Window.Status, _view.Shown);
        Assert.AreEqual("Connecting...", _view.Message);
    }

    [Test]
    public void NewGame_WithoutSave_HostsAtOnce()
    {
        _title.NewGameClicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "reset", "save", "host" }, Log);
        Assert.AreEqual(Window.Status, _view.Shown);
    }

    [Test]
    public void NewGame_WithSave_AsksFirst()
    {
        BeginWithSave();
        _title.NewGameClicks.OnNext(Unit.Default);

        Assert.AreEqual(Window.Confirm, _view.Shown);
        CollectionAssert.IsEmpty(Log);
    }

    [Test]
    public void NewGameConfirmed_ResetsSavesAndHosts()
    {
        BeginWithSave();
        _title.NewGameClicks.OnNext(Unit.Default);
        _view.NewGameConfirms.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "reset", "save", "host" }, Log);
        Assert.AreEqual(Window.Status, _view.Shown);
        Assert.AreEqual("Connecting...", _view.Message);
        Assert.IsNull(_title.Save);
    }

    [Test]
    public void NewGameConfirmed_Twice_HostsOnce()
    {
        BeginWithSave();
        _view.NewGameConfirms.OnNext(Unit.Default);
        _view.NewGameConfirms.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "reset", "save", "host" }, Log);
    }

    [Test]
    public void NewGame_AfterBack_CanStartAgain()
    {
        _title.NewGameClicks.OnNext(Unit.Default);
        _view.BackClicks.OnNext(Unit.Default);
        _title.NewGameClicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "reset", "save", "host", "shutdown", "reset", "save", "host" }, Log);
    }

    [Test]
    public void NewGameCancelled_KeepsSave()
    {
        BeginWithSave();
        _title.NewGameClicks.OnNext(Unit.Default);
        _view.NewGameCancels.OnNext(Unit.Default);

        Assert.AreEqual(Window.None, _view.Shown);
        Assert.IsTrue(_store.Progress);
        CollectionAssert.IsEmpty(Log);
    }

    [Test]
    public void Join_OpensCodeWindowWithEmptyMessage()
    {
        _view.Message = "old";
        _title.JoinClicks.OnNext(Unit.Default);

        Assert.AreEqual(Window.Join, _view.Shown);
        Assert.AreEqual(string.Empty, _view.Message);
        CollectionAssert.IsEmpty(Log);
    }

    [Test]
    public void JoinCode_PassesTypedCode()
    {
        _title.JoinClicks.OnNext(Unit.Default);
        _view.JoinClicks.OnNext("ab12cd");

        CollectionAssert.AreEqual(new[] { "client:ab12cd" }, Log);
        Assert.AreEqual("Connecting...", _view.Message);
    }

    [Test]
    public void JoinFailed_KeepsCodeWindowSoItCanBeRetyped()
    {
        _title.JoinClicks.OnNext(Unit.Default);
        _view.JoinClicks.OnNext("ab12cd");
        _connection.Disconnected.OnNext(CoopDisconnectReason.CONNECT_FAILED);

        Assert.AreEqual(Window.Join, _view.Shown);
        Assert.AreEqual("Could not connect", _view.Message);
    }

    [Test]
    public void HostFailed_ShowsReason_AndSaveAgain()
    {
        BeginWithSave();
        _title.ContinueClicks.OnNext(Unit.Default);
        _connection.Disconnected.OnNext(CoopDisconnectReason.CONNECT_FAILED);

        Assert.AreEqual(Window.Status, _view.Shown);
        Assert.AreEqual("Could not connect", _view.Message);
        Assert.IsNotNull(_title.Save);
    }

    [Test]
    public void Connected_KeepsConnectingUntilCoopSceneOpens()
    {
        _title.NewGameClicks.OnNext(Unit.Default);
        _connection.Connected.OnNext(Unit.Default);

        Assert.AreEqual(Window.Status, _view.Shown);
        Assert.AreEqual("Connecting...", _view.Message);
    }

    [Test]
    public void Back_StopsConnectingAndHidesWindow()
    {
        _title.JoinClicks.OnNext(Unit.Default);
        _view.BackClicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "shutdown" }, Log);
        Assert.AreEqual(Window.None, _view.Shown);
    }
}
