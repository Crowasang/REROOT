using System.Collections.Generic;
using NUnit.Framework;
using R3;
using UnityEngine;

// 나가기 버튼: 내 플레이어가 있고 커서가 풀렸을 때만 보이고, 누르면 접속을 끊는다.
public class LeavePresenterTests
{
    private sealed class FakeLeaveView : ILeaveView
    {
        public readonly Subject<Unit> Clicks = new();
        public bool IsVisible;

        public Observable<Unit> OnLeaveClicked => Clicks;

        public void SetVisible(bool _isVisible) => IsVisible = _isVisible;
    }

    private sealed class FakeConnection : IConnectionService
    {
        public readonly List<string> Calls = new();

        public Observable<Unit> OnConnected => Observable.Never<Unit>();
        public Observable<string> OnDisconnected => Observable.Never<string>();
        public ReadOnlyReactiveProperty<string> JoinCode { get; } = new ReactiveProperty<string>(string.Empty);
        public bool IsHost { get; set; }

        public void StartHost() => Calls.Add("host");

        public void StartClient(string _input) => Calls.Add("client");

        public void Shutdown() => Calls.Add("shutdown");
    }

    private sealed class FakeCursor : ICoopCursor
    {
        public readonly ReactiveProperty<bool> Locked = new(false);

        public ReadOnlyReactiveProperty<bool> IsLocked => Locked;

        public void Lock() => Locked.Value = true;

        public void Unlock() => Locked.Value = false;
    }

    private FakeLeaveView _view;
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
        _connection = new FakeConnection();
        _cursor = new FakeCursor();
        _registry = new LocalPlayerRegistry();
        _playerObject = new GameObject("Player");
        _player = _playerObject.AddComponent<CoopPlayer>();
        _presenter = new LeavePresenter(_view, _connection, _registry, _cursor);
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
    public void PlayerWithLockedCursor_Hidden()
    {
        _cursor.Locked.Value = true;
        _registry.Set(_player);

        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void PlayerWithUnlockedCursor_Visible()
    {
        _cursor.Locked.Value = true;
        _registry.Set(_player);
        _cursor.Locked.Value = false;

        Assert.IsTrue(_view.IsVisible);
    }

    [Test]
    public void PlayerGone_HidesEvenIfCursorUnlocked()
    {
        _registry.Set(_player);
        _registry.Clear(_player);

        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void Click_ShutsDownAndHides()
    {
        _registry.Set(_player);
        _view.Clicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "shutdown" }, _connection.Calls);
        Assert.IsFalse(_view.IsVisible);
    }
}
