using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using R3;

// 엔딩 창: 이번 세션에 베는 중 → 엔딩으로 바뀔 때만 열고, 걸린 시간·REROOT 횟수를 보인다. Title은 저장 후 끊기.
public class EndingPresenterTests
{
    private sealed class FakeEndingView : IEndingView
    {
        public readonly Subject<Unit> TitleClicks = new();
        public readonly Subject<Unit> ContinueClicks = new();
        public bool IsShown;
        public double? Stats;

        public Observable<Unit> OnTitleClicked => TitleClicks;
        public Observable<Unit> OnContinueClicked => ContinueClicks;

        public void Show() => IsShown = true;

        public void Hide() => IsShown = false;

        public void SetStats(double _playSeconds) => Stats = _playSeconds;
    }

    private sealed class FakeConnection : IConnectionService
    {
        public readonly List<string> Calls = new();
        public readonly ReactiveProperty<string> Code = new(string.Empty);

        public Observable<Unit> OnConnected => Observable.Never<Unit>();
        public Observable<string> OnDisconnected => Observable.Never<string>();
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

        public UniTask SaveAsync()
        {
            _calls.Add("save");
            return UniTask.CompletedTask;
        }

        public void ResetAll() => _calls.Add("reset");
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
        public void CloseWindow(bool _relock) => Locked.Value = _relock;

        public void CloseMenu() => Locked.Value = true;
    }

    private FakeEndingView _view;
    private FakeCoopRun _run;
    private FakeConnection _connection;
    private FakeCursor _cursor;
    private EndingPresenter _presenter;

    private void CreatePresenter()
    {
        _presenter = new EndingPresenter(_view, _run, _cursor, _connection, new FakeSave(_connection.Calls));
        _presenter.Start();
    }

    [SetUp]
    public void SetUp()
    {
        _view = new FakeEndingView();
        _run = new FakeCoopRun();
        _connection = new FakeConnection();
        _cursor = new FakeCursor();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter?.Dispose();
    }

    // 숲을 다 벤 뒤(Cleared) 세계수가 쓰러져 심기 연출(Planting)이 끝나면 엔딩(Ended)
    private void EndRun()
    {
        _run.StateValue.Value = CoopRunState.Cleared;
        _run.StateValue.Value = CoopRunState.Planting;
        _run.StateValue.Value = CoopRunState.Ended;
    }

    [Test]
    public void PlayingToCleared_DoesNotShow()
    {
        CreatePresenter();

        _run.StateValue.Value = CoopRunState.Cleared;

        Assert.IsFalse(_view.IsShown);
    }

    [Test]
    public void PlayingToEnded_DoesNotShow()
    {
        CreatePresenter();

        _run.StateValue.Value = CoopRunState.Ended;

        Assert.IsFalse(_view.IsShown);
    }

    [Test]
    public void ClearedToPlanting_DoesNotShow()
    {
        CreatePresenter();

        _run.StateValue.Value = CoopRunState.Cleared;
        _run.StateValue.Value = CoopRunState.Planting;

        Assert.IsFalse(_view.IsShown);
    }

    [Test]
    public void ClearedToEnded_DoesNotShow()
    {
        CreatePresenter();

        _run.StateValue.Value = CoopRunState.Cleared;
        _run.StateValue.Value = CoopRunState.Ended;

        Assert.IsFalse(_view.IsShown);
    }

    [Test]
    public void Ending_ShowsPlayTimeOnly()
    {
        CreatePresenter();
        _run.EndingPlaySecondsValue.Value = 9000;

        EndRun();

        Assert.IsTrue(_view.IsShown);
        Assert.AreEqual(9000d, _view.Stats);
        Assert.IsFalse(_cursor.Locked.Value);
    }

    [Test]
    public void AlreadyEndedAtStart_DoesNotShow()
    {
        _run.StateValue.Value = CoopRunState.Ended;

        CreatePresenter();

        Assert.IsFalse(_view.IsShown);
    }

    [Test]
    public void PlaySecondsArriveLater_UpdatesStats()
    {
        CreatePresenter();
        EndRun();

        _run.EndingPlaySecondsValue.Value = 7200;

        Assert.AreEqual(7200d, _view.Stats);
    }

    [Test]
    public void TitleClicked_Host_SavesThenShutsDown()
    {
        _connection.IsHost = true;
        CreatePresenter();
        EndRun();

        _view.TitleClicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "save", "shutdown" }, _connection.Calls);
        Assert.IsFalse(_view.IsShown);
    }

    [Test]
    public void TitleClicked_Client_ShutsDownWithoutSave()
    {
        _connection.IsHost = false;
        CreatePresenter();
        EndRun();

        _view.TitleClicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { "shutdown" }, _connection.Calls);
    }

    // 연출·크레딧·엔딩 창 동안 Tab·M을 누르면 커서가 잠겨 엔딩 창 버튼을 못 누르게 되던 버그
    [Test]
    public void Planting_BlocksOtherWindows_UntilEndingClosed()
    {
        CreatePresenter();
        _run.StateValue.Value = CoopRunState.Cleared;
        Assert.IsFalse(_cursor.WindowsBlocked.Value);

        _run.StateValue.Value = CoopRunState.Planting;
        Assert.IsTrue(_cursor.WindowsBlocked.Value);
        _run.StateValue.Value = CoopRunState.Ended;
        Assert.IsTrue(_cursor.WindowsBlocked.Value);

        _view.ContinueClicks.OnNext(Unit.Default);
        Assert.IsFalse(_cursor.WindowsBlocked.Value);
    }

    [Test]
    public void AlreadyEndedAtStart_DoesNotBlockOtherWindows()
    {
        _run.StateValue.Value = CoopRunState.Ended;

        CreatePresenter();

        Assert.IsFalse(_cursor.WindowsBlocked.Value);
    }

    [Test]
    public void ContinueClicked_HidesAndRelocks()
    {
        CreatePresenter();
        EndRun();

        _view.ContinueClicks.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsShown);
        Assert.IsTrue(_cursor.Locked.Value);
    }
}
