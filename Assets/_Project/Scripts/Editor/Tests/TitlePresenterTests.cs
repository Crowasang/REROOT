using NUnit.Framework;
using R3;

// 메인 화면: Play는 접속 창을, Settings는 설정 창을 열고(값 반영은 SettingsPresenterTests), Quit은 게임을 끈다.
public class TitlePresenterTests
{
    private sealed class FakeTitleView : ITitleView
    {
        public readonly Subject<Unit> CoopClicks = new();
        public readonly Subject<Unit> SettingsClicks = new();
        public readonly Subject<Unit> QuitClicks = new();

        public Observable<Unit> OnCoopClicked => CoopClicks;
        public Observable<Unit> OnSettingsClicked => SettingsClicks;
        public Observable<Unit> OnQuitClicked => QuitClicks;
    }

    private sealed class FakeQuitter : IApplicationQuitter
    {
        public int QuitCount;

        public void Quit() => QuitCount++;
    }

    private sealed class FakeConnectView : IConnectView
    {
        public bool IsShown;
        public string Message = "old";

        public Observable<Unit> OnHostClicked => Observable.Empty<Unit>();
        public Observable<string> OnJoinClicked => Observable.Empty<string>();
        public Observable<Unit> OnBackClicked => Observable.Empty<Unit>();
        public Observable<Unit> OnNewGameClicked => Observable.Empty<Unit>();
        public Observable<Unit> OnNewGameConfirmed => Observable.Empty<Unit>();
        public Observable<Unit> OnNewGameCancelled => Observable.Empty<Unit>();

        public void SetHasSave(bool _hasSave) { }

        public void ShowNewGameConfirm() { }

        public void HideNewGameConfirm() { }

        public void ShowMessage(string _english) => Message = _english;

        public void Show() => IsShown = true;

        public void Hide() => IsShown = false;
    }

    private FakeTitleView _title;
    private FakeSettingsView _settingsView;
    private FakeConnectView _connectView;
    private FakeQuitter _quitter;
    private TitlePresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _title = new FakeTitleView();
        _settingsView = new FakeSettingsView();
        _connectView = new FakeConnectView();
        _quitter = new FakeQuitter();
        _presenter = new TitlePresenter(_title, _settingsView, _connectView, _quitter);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
    }

    [Test]
    public void Coop_OpensConnectWindowWithEmptyMessage()
    {
        _title.CoopClicks.OnNext(Unit.Default);

        Assert.IsTrue(_connectView.IsShown);
        Assert.AreEqual(string.Empty, _connectView.Message);
    }

    [Test]
    public void Settings_OpensSettingsWindow()
    {
        _title.SettingsClicks.OnNext(Unit.Default);

        Assert.IsTrue(_settingsView.IsShown);
    }

    [Test]
    public void Quit_QuitsGame()
    {
        _title.QuitClicks.OnNext(Unit.Default);

        Assert.AreEqual(1, _quitter.QuitCount);
    }
}
