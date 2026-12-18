using NUnit.Framework;
using R3;

// 로딩 화면 프레젠터: 접속되면 화면을 열고, 끊기면 닫는다. 화면은 LoadingGate가 보일 때만 켠다.
public class LoadingScreenPresenterTests
{
    private sealed class FakeLoadingScreenView : ILoadingScreenView
    {
        public bool IsVisible;

        public void SetVisible(bool _isVisible) => IsVisible = _isVisible;
    }

    private FakeConnectionService _connection;
    private LoadingGate _gate;
    private FakeLoadingScreenView _view;
    private LoadingScreenPresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _connection = new FakeConnectionService();
        _gate = new LoadingGate();
        _view = new FakeLoadingScreenView();
        _presenter = new LoadingScreenPresenter(_gate, _connection, _view);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        _gate.Dispose();
    }

    [Test]
    public void Start_HidesView()
    {
        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void Connected_ShowsView()
    {
        _connection.Connected.OnNext(Unit.Default);

        Assert.IsTrue(_view.IsVisible);
    }

    [Test]
    public void Disconnected_HidesView()
    {
        _connection.Connected.OnNext(Unit.Default);
        _connection.Disconnected.OnNext("Host left");

        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void BothReady_HidesView()
    {
        _connection.Connected.OnNext(Unit.Default);
        _gate.ReportPlayerReady();
        _gate.ReportForestReady();

        Assert.IsFalse(_view.IsVisible);
    }
}
