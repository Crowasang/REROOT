using NUnit.Framework;
using R3;

// 메인 화면: Settings는 설정 창을(값 반영은 SettingsPresenterTests), Credits는 만든 사람들 창을 열고, Quit은 게임을 끈다.
// 이어하기·처음부터·참가하기는 ConnectPresenterTests가 본다.
public class TitlePresenterTests
{
    private sealed class FakeCreditsView : ITitleCreditsView
    {
        public readonly Subject<Unit> CloseClicks = new();
        public bool IsShown = true;

        public Observable<Unit> OnCloseClicked => CloseClicks;

        public void Show() => IsShown = true;

        public void Hide() => IsShown = false;
    }

    private sealed class FakeQuitter : IApplicationQuitter
    {
        public int QuitCount;

        public void Quit() => QuitCount++;
    }

    private FakeTitleView _title;
    private FakeSettingsView _settingsView;
    private FakeCreditsView _creditsView;
    private FakeQuitter _quitter;
    private TitlePresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _title = new FakeTitleView();
        _settingsView = new FakeSettingsView();
        _creditsView = new FakeCreditsView();
        _quitter = new FakeQuitter();
        _presenter = new TitlePresenter(_title, _settingsView, _creditsView, _quitter);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
    }

    [Test]
    public void Settings_OpensSettingsWindow()
    {
        _title.SettingsClicks.OnNext(Unit.Default);

        Assert.IsTrue(_settingsView.IsShown);
    }

    [Test]
    public void Credits_OpensAndCloses()
    {
        Assert.IsFalse(_creditsView.IsShown);

        _title.CreditsClicks.OnNext(Unit.Default);
        Assert.IsTrue(_creditsView.IsShown);

        _creditsView.CloseClicks.OnNext(Unit.Default);
        Assert.IsFalse(_creditsView.IsShown);
    }

    [Test]
    public void Quit_QuitsGame()
    {
        _title.QuitClicks.OnNext(Unit.Default);

        Assert.AreEqual(1, _quitter.QuitCount);
    }
}
