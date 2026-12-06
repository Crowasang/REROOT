using System.Collections.Generic;
using NUnit.Framework;
using R3;

// 협동 접속 화면: 누르면 접속 시도, 접속되면 닫고, 끊기면 다시 열어 이유를 보여 준다.
public class ConnectPresenterTests
{
    private sealed class FakeConnectView : IConnectView
    {
        public readonly Subject<Unit> HostClicks = new();
        public readonly Subject<string> JoinClicks = new();
        public readonly Subject<Unit> BackClicks = new();
        public bool IsShown;
        public string Message;

        public Observable<Unit> OnHostClicked => HostClicks;
        public Observable<string> OnJoinClicked => JoinClicks;
        public Observable<Unit> OnBackClicked => BackClicks;

        public void ShowMessage(string _english) => Message = _english;

        public void Show() => IsShown = true;

        public void Hide() => IsShown = false;
    }

    private sealed class FakeConnectionService : IConnectionService
    {
        public readonly Subject<Unit> Connected = new();
        public readonly Subject<string> Disconnected = new();
        public readonly List<string> Calls = new();

        public Observable<Unit> OnConnected => Connected;
        public Observable<string> OnDisconnected => Disconnected;
        public ReadOnlyReactiveProperty<string> JoinCode { get; } = new ReactiveProperty<string>(string.Empty);

        public void StartHost() => Calls.Add("host");

        public void StartClient(string _input) => Calls.Add("client:" + _input);

        public void Shutdown() => Calls.Add("shutdown");
    }

    private FakeConnectView _view;
    private FakeConnectionService _connection;
    private FakeSceneLoader _sceneLoader;
    private ConnectPresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _view = new FakeConnectView();
        _connection = new FakeConnectionService();
        _sceneLoader = new FakeSceneLoader();
        _presenter = new ConnectPresenter(_view, _connection, _sceneLoader);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
    }

    [Test]
    public void Start_ShowsPanel()
    {
        Assert.IsTrue(_view.IsShown);
    }

    [Test]
    public void Back_LoadsTitleScene()
    {
        _view.BackClicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { SceneId.Title }, _sceneLoader.Loaded);
        CollectionAssert.IsEmpty(_connection.Calls);
    }

    [Test]
    public void Host_StartsHostAndShowsConnecting()
    {
        _view.HostClicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "host" }, _connection.Calls);
        Assert.AreEqual("Connecting...", _view.Message);
    }

    [Test]
    public void Join_PassesTypedAddress()
    {
        _view.JoinClicks.OnNext("192.168.0.5:9000");

        CollectionAssert.AreEqual(new[] { "client:192.168.0.5:9000" }, _connection.Calls);
        Assert.AreEqual("Connecting...", _view.Message);
    }

    [Test]
    public void Connected_HidesPanel()
    {
        _connection.Connected.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsShown);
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
}
