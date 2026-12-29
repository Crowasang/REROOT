using NUnit.Framework;

// 로딩 화면 열고 닫기: 접속되면 열고, 내 플레이어와 숲이 둘 다 준비되면 닫는다.
public class LoadingGateTests
{
    private LoadingGate _gate;

    [SetUp]
    public void SetUp()
    {
        _gate = new LoadingGate();
    }

    [TearDown]
    public void TearDown()
    {
        _gate.Dispose();
    }

    [Test]
    public void Begin_ShowsUntilBothReady()
    {
        _gate.Begin();
        Assert.IsTrue(_gate.IsVisible.CurrentValue);

        _gate.ReportPlayerReady();
        Assert.IsTrue(_gate.IsVisible.CurrentValue);

        _gate.ReportForestReady();
        Assert.IsFalse(_gate.IsVisible.CurrentValue);
    }

    [Test]
    public void ReadyOrder_DoesNotMatter()
    {
        _gate.Begin();
        _gate.ReportForestReady();
        Assert.IsTrue(_gate.IsVisible.CurrentValue);

        _gate.ReportPlayerReady();
        Assert.IsFalse(_gate.IsVisible.CurrentValue);
    }

    [Test]
    public void Cancel_Hides()
    {
        _gate.Begin();
        _gate.Cancel();

        Assert.IsFalse(_gate.IsVisible.CurrentValue);
    }

    [Test]
    public void ReadyWithoutBegin_StaysHidden()
    {
        _gate.ReportPlayerReady();
        _gate.ReportForestReady();

        Assert.IsFalse(_gate.IsVisible.CurrentValue);
    }

    [Test]
    public void Begin_ClearsOldReady()
    {
        _gate.Begin();
        _gate.ReportPlayerReady();
        _gate.ReportForestReady();

        _gate.Begin();

        Assert.IsTrue(_gate.IsVisible.CurrentValue);
    }
}
