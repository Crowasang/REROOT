using System;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using R3;

// 메인 화면: 협동 플레이는 협동 씬으로, 설정은 창을 열고 값을 반영하며, 종료는 게임을 끈다.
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

    private sealed class FakeSettingsView : ISettingsView
    {
        public readonly Subject<float> Music = new();
        public readonly Subject<float> Sfx = new();
        public readonly Subject<Language> Languages = new();
        public readonly Subject<Unit> Closes = new();
        public bool IsShown;
        public (float, float, Language) Drawn;

        public Observable<float> OnMusicVolumeChanged => Music;
        public Observable<float> OnSfxVolumeChanged => Sfx;
        public Observable<Language> OnLanguagePicked => Languages;
        public Observable<Unit> OnCloseClicked => Closes;

        public void Show() => IsShown = true;

        public void Hide() => IsShown = false;

        public void SetSettings(float _musicVolume, float _sfxVolume, Language _language) => Drawn = (_musicVolume, _sfxVolume, _language);
    }

    private sealed class FakeSettings : ISettingsService
    {
        public readonly ReactiveProperty<float> Music = new(1f);
        public readonly ReactiveProperty<float> Sfx = new(1f);

        public ReadOnlyReactiveProperty<float> MusicVolume => Music;
        public ReadOnlyReactiveProperty<float> SfxVolume => Sfx;

        public void SetMusicVolume(float _volume) => Music.Value = _volume;

        public void SetSfxVolume(float _volume) => Sfx.Value = _volume;
    }

    private sealed class FakeLocalization : ILocalizationService
    {
        public readonly ReactiveProperty<Language> Current = new(global::Language.English);

        public ReadOnlyReactiveProperty<Language> Language => Current;

        public void SetLanguage(Language _value) => Current.Value = _value;

        public string Text(string _english) => _english;

        public string Format(string _englishFormat, params object[] _args) => string.Format(_englishFormat, _args);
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

        public void ShowMessage(string _english) => Message = _english;

        public void Show() => IsShown = true;

        public void Hide() => IsShown = false;
    }

    private FakeTitleView _title;
    private FakeSettingsView _settingsView;
    private FakeSettings _settings;
    private FakeLocalization _localization;
    private FakeConnectView _connectView;
    private FakeQuitter _quitter;
    private TitlePresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _title = new FakeTitleView();
        _settingsView = new FakeSettingsView();
        _settings = new FakeSettings();
        _localization = new FakeLocalization();
        _connectView = new FakeConnectView();
        _quitter = new FakeQuitter();
        _presenter = new TitlePresenter(_title, _settingsView, _settings, _localization, _connectView, _quitter);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
    }

    [Test]
    public void Start_HidesSettingsAndDrawsCurrentValues()
    {
        Assert.IsFalse(_settingsView.IsShown);
        Assert.AreEqual((1f, 1f, Language.English), _settingsView.Drawn);
    }

    [Test]
    public void Coop_OpensConnectWindowWithEmptyMessage()
    {
        _title.CoopClicks.OnNext(Unit.Default);

        Assert.IsTrue(_connectView.IsShown);
        Assert.AreEqual(string.Empty, _connectView.Message);
    }

    [Test]
    public void Settings_OpensAndCloses()
    {
        _title.SettingsClicks.OnNext(Unit.Default);
        Assert.IsTrue(_settingsView.IsShown);

        _settingsView.Closes.OnNext(Unit.Default);
        Assert.IsFalse(_settingsView.IsShown);
    }

    [Test]
    public void SettingsChanges_AreAppliedAndRedrawn()
    {
        _settingsView.Music.OnNext(0.3f);
        _settingsView.Sfx.OnNext(0.6f);
        _settingsView.Languages.OnNext(Language.Korean);

        Assert.AreEqual(0.3f, _settings.MusicVolume.CurrentValue);
        Assert.AreEqual(0.6f, _settings.SfxVolume.CurrentValue);
        Assert.AreEqual(Language.Korean, _localization.Language.CurrentValue);
        Assert.AreEqual((0.3f, 0.6f, Language.Korean), _settingsView.Drawn);
    }

    [Test]
    public void Quit_QuitsGame()
    {
        _title.QuitClicks.OnNext(Unit.Default);

        Assert.AreEqual(1, _quitter.QuitCount);
    }
}
