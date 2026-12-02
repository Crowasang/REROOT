using NUnit.Framework;
using UnityEngine;

// 늘 떠 있는 화면: HUD는 숲에서 세션 중일 때만 보이고, 결과·강화 화면에서는 숨는다.
// 플레이어가 때릴 때마다 대미지 숫자를 띄운다(치명타 여부도 넘긴다).
public class UIManagerTests
{
    private FakeHudView _hud;
    private FakePauseView _pauseView;
    private FakeSessionService _session;
    private FakePauseService _pause;
    private FakeSessionTimer _timer;
    private Wallet _wallet;
    private FakePlayerSpawner _spawner;
    private FakeDamageNumberView _damageNumbers;
    private UIManager _manager;
    private SettingsService _settings;
    private LocalizationService _localization;

    [SetUp]
    public void SetUp()
    {
        _hud = new FakeHudView();
        _pauseView = new FakePauseView();
        _session = new FakeSessionService();
        _pause = new FakePauseService();
        _timer = new FakeSessionTimer();
        _wallet = new Wallet();
        _spawner = new FakePlayerSpawner();
        _damageNumbers = new FakeDamageNumberView();
        _settings = new SettingsService();
        _localization = new LocalizationService(null);
        _localization.SetLanguage(Language.English);
        _manager = new UIManager(_hud, _pauseView, _session, _pause, _timer, _wallet, _spawner, _damageNumbers, _settings, _localization);
        _manager.Start();
    }

    [Test]
    public void PauseSettings_ShowCurrentValues_AndApplyChanges()
    {
        Assert.AreEqual((1f, 1f, Language.English), _pauseView.Settings);

        _pauseView.MusicChanges.OnNext(0.3f);
        _pauseView.SfxChanges.OnNext(0.6f);
        _pauseView.LanguagePicks.OnNext(Language.Korean);

        Assert.AreEqual(0.3f, _settings.MusicVolume.CurrentValue, 0.0001f);
        Assert.AreEqual(0.6f, _settings.SfxVolume.CurrentValue, 0.0001f);
        Assert.AreEqual(Language.Korean, _localization.Language.CurrentValue);
        Assert.AreEqual(Language.Korean, _pauseView.Settings.language);
    }

    [Test]
    public void PlayerHits_ShowsDamageNumber()
    {
        FakePlayerControl _player = new();
        _spawner.PlayerValue.Value = _player;

        _player.Hits.OnNext(new DamageHit(new Vector3(1f, 0f, 2f), 3, false));
        _player.Hits.OnNext(new DamageHit(new Vector3(4f, 0f, 5f), 6, true));

        Assert.AreEqual(2, _damageNumbers.Shown.Count);
        Assert.AreEqual((new Vector3(1f, 0f, 2f), 3, false), _damageNumbers.Shown[0]);
        Assert.AreEqual((new Vector3(4f, 0f, 5f), 6, true), _damageNumbers.Shown[1]);
    }

    [Test]
    public void PlayerSpawnedLater_StillShowsDamageNumber()
    {
        // UIManager가 먼저 시작하고 플레이어가 나중에 생겨도 타격을 받아야 한다.
        FakePlayerControl _player = new();

        _spawner.PlayerValue.Value = _player;
        _player.Hits.OnNext(new DamageHit(Vector3.zero, 1, false));

        Assert.AreEqual(1, _damageNumbers.Shown.Count);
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
