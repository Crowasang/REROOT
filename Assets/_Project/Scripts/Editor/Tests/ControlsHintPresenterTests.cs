using NUnit.Framework;

// 조작키 안내 프레젠터: 내 로딩이 끝나면 화면 아래 안내를 한 번 띄운다.
public class ControlsHintPresenterTests
{
    private sealed class FakeControlsHintView : IControlsHintView
    {
        public int ShowCount;

        public void Show() => ShowCount++;
    }

    private LoadingGate _gate;
    private FakeControlsHintView _view;
    private ControlsHintPresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _gate = new LoadingGate();
        _view = new FakeControlsHintView();
        _presenter = new ControlsHintPresenter(_gate, _view);
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        _gate.Dispose();
    }

    [Test]
    public void WhileLoading_DoesNotShow()
    {
        _gate.Begin();
        _presenter.Start();

        Assert.AreEqual(0, _view.ShowCount);
    }

    [Test]
    public void LoadingDone_ShowsOnce()
    {
        _gate.Begin();
        _presenter.Start();

        _gate.ReportPlayerReady();
        _gate.ReportForestReady();

        Assert.AreEqual(1, _view.ShowCount);
    }

    [Test]
    public void AlreadyLoaded_ShowsOnStart()
    {
        _presenter.Start();

        Assert.AreEqual(1, _view.ShowCount);
    }

    [Test]
    public void LoadingAgain_DoesNotShowTwice()
    {
        _presenter.Start();

        _gate.Begin();
        _gate.ReportPlayerReady();
        _gate.ReportForestReady();

        Assert.AreEqual(1, _view.ShowCount);
    }
}
