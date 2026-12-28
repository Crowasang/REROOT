using System.Collections.Generic;
using NUnit.Framework;
using R3;

// 협동 세션 흐름: 호스트가 접속되면 협동 씬을 불러오고, 협동 씬에서 끊기면 이유를 맡겨 두고 메인 화면으로 간다.
public class CoopSessionFlowTests
{
    private sealed class FakeConnection : IConnectionService
    {
        public readonly Subject<Unit> Connected = new();
        public readonly Subject<string> Disconnected = new();

        public Observable<Unit> OnConnected => Connected;
        public Observable<string> OnDisconnected => Disconnected;
        public ReadOnlyReactiveProperty<string> JoinCode { get; } = new ReactiveProperty<string>(string.Empty);
        public bool IsHost { get; set; }

        public void StartHost()
        {
        }

        public void StartClient(string _input)
        {
        }

        public void Shutdown()
        {
        }
    }

    private sealed class FakeSwitcher : ICoopSceneSwitcher
    {
        public readonly List<string> Calls = new();

        public bool IsInCoopScene { get; set; }

        public void LoadCoopScene() => Calls.Add("coop");
    }

    private FakeConnection _connection;
    private FakeSwitcher _switcher;
    private FakeSceneLoader _sceneLoader;
    private CoopSessionFlow _flow;

    [SetUp]
    public void SetUp()
    {
        _connection = new FakeConnection();
        _switcher = new FakeSwitcher();
        _sceneLoader = new FakeSceneLoader();
        _flow = new CoopSessionFlow(_connection, _switcher, _sceneLoader);
        _flow.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _flow.Dispose();
    }

    [Test]
    public void HostConnected_LoadsCoopScene()
    {
        _connection.IsHost = true;
        _connection.Connected.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "coop" }, _switcher.Calls);
    }

    [Test]
    public void ClientConnected_WaitsForHostScene()
    {
        _connection.IsHost = false;
        _connection.Connected.OnNext(Unit.Default);

        CollectionAssert.IsEmpty(_switcher.Calls);
    }

    [Test]
    public void DisconnectedInCoopScene_ReturnsToTitleWithReason()
    {
        _switcher.IsInCoopScene = true;
        _connection.Disconnected.OnNext(CoopDisconnectReason.HOST_LEFT);

        CollectionAssert.AreEqual(new[] { SceneId.Title }, _sceneLoader.Loaded);
        Assert.AreEqual(CoopDisconnectReason.HOST_LEFT, _flow.TakePendingMessage());
        Assert.AreEqual(string.Empty, _flow.TakePendingMessage());
    }

    // 참가자가 협동 씬을 불러오는 도중 호스트가 나가면, 씬이 다 열린 뒤 메인 화면으로 돌려보내질 때 이유가 보여야 한다.
    [Test]
    public void DisconnectedWhileEntering_KeepsReasonForTitle()
    {
        _connection.IsHost = false;
        _connection.Connected.OnNext(Unit.Default);
        _switcher.IsInCoopScene = false;

        _connection.Disconnected.OnNext(CoopDisconnectReason.HOST_LEFT);

        CollectionAssert.IsEmpty(_sceneLoader.Loaded);
        Assert.AreEqual(CoopDisconnectReason.HOST_LEFT, _flow.TakePendingMessage());
    }

    [Test]
    public void DisconnectedOnTitle_StaysAndKeepsNoMessage()
    {
        _switcher.IsInCoopScene = false;
        _connection.Disconnected.OnNext(CoopDisconnectReason.WRONG_CODE);

        CollectionAssert.IsEmpty(_sceneLoader.Loaded);
        Assert.AreEqual(string.Empty, _flow.TakePendingMessage());
    }
}
