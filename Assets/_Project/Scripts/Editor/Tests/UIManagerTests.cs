using NUnit.Framework;

// 늘 떠 있는 화면: HUD는 숲에서 세션 중일 때만 보이고, 결과·강화 화면에서는 숨는다.
public class UIManagerTests
{
    private FakeHudView _hud;
    private FakePauseView _pauseView;
    private FakeSessionService _session;
    private FakePauseService _pause;
    private FakeSessionTimer _timer;
    private Wallet _wallet;
    private UIManager _manager;

    [SetUp]
    public void SetUp()
    {
        _hud = new FakeHudView();
        _pauseView = new FakePauseView();
        _session = new FakeSessionService();
        _pause = new FakePauseService();
        _timer = new FakeSessionTimer();
        _wallet = new Wallet();
        _manager = new UIManager(_hud, _pauseView, _session, _pause, _timer, _wallet);
        _manager.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _manager.Dispose();
        _wallet.Dispose();
    }

    [Test]
    public void NoSession_HudHidden()
    {
        Assert.IsFalse(_hud.IsShown);
    }

    [Test]
    public void SessionStarts_HudShown()
    {
        _session.StartSession();

        Assert.IsTrue(_hud.IsShown);
    }

    [Test]
    public void SessionEnds_HudHidden()
    {
        _session.StartSession();
        _session.EndSession(SessionEndReason.TimeUp);

        Assert.IsFalse(_hud.IsShown);
    }

    [Test]
    public void WoodChanges_HudUpdated()
    {
        _wallet.AddWood(25);

        Assert.AreEqual(25, _hud.Wood);
    }
}
