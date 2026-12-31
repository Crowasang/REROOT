using NUnit.Framework;
using R3;

// 설정 창: 처음엔 숨기고 지금 값을 그리며, 슬라이더·언어는 설정에 반영하고, 닫기는 창을 숨긴다(메인 화면·ESC 메뉴 공용).
public class SettingsPresenterTests
{
    private sealed class FakeLocalization : ILocalizationService
    {
        public readonly ReactiveProperty<Language> Current = new(global::Language.English);

        public ReadOnlyReactiveProperty<Language> Language => Current;

        public void SetLanguage(Language _value) => Current.Value = _value;

        public string Text(string _english) => _english;

        public string Format(string _englishFormat, params object[] _args) => string.Format(_englishFormat, _args);
    }

    private FakeSettingsView _view;
    private SettingsService _settings;
    private FakeLocalization _localization;
    private SettingsPresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _view = new FakeSettingsView { IsShown = true };
        _settings = new SettingsService();
        _settings.SetQuality(GraphicsQuality.High);
        _settings.SetFullscreen(true);
        _localization = new FakeLocalization();
        _presenter = new SettingsPresenter(_view, _settings, _localization);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        _settings.Dispose();
    }

    [Test]
    public void Start_HidesAndDrawsCurrentValues()
    {
        Assert.IsFalse(_view.IsShown);
        Assert.AreEqual((1f, 1f, 1f, Language.English), _view.Drawn);
    }

    [Test]
    public void Options_AreAppliedAndRedrawn()
    {
        Assert.AreEqual((false, false, 1f), _view.DrawnOptions);

        _view.ChopToggles.OnNext(true);
        _view.Mutes.OnNext(true);
        _view.Brightnesses.OnNext(1.25f);

        Assert.AreEqual((true, true, 1.25f), _view.DrawnOptions);

        _view.Resets.OnNext(Unit.Default);
        Assert.AreEqual((false, false, 1f), _view.DrawnOptions);
    }

    [Test]
    public void Graphics_AreAppliedAndRedrawn()
    {
        Assert.AreEqual((60, GraphicsQuality.High, true), _view.DrawnGraphics);

        _view.Limits.OnNext(FrameRatePolicy.MONITOR);
        _view.Qualities.OnNext(GraphicsQuality.Low);
        _view.Fullscreens.OnNext(false);

        Assert.AreEqual(FrameRatePolicy.MONITOR, _settings.FrameLimit.CurrentValue);
        Assert.AreEqual((FrameRatePolicy.MONITOR, GraphicsQuality.Low, false), _view.DrawnGraphics);
    }

    [Test]
    public void Close_Hides()
    {
        _view.Show();
        _view.Closes.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsShown);
    }

    [Test]
    public void Changes_AreAppliedAndRedrawn()
    {
        _view.Master.OnNext(0.5f);
        _view.Music.OnNext(0.3f);
        _view.Sfx.OnNext(0.6f);
        _view.Languages.OnNext(Language.Korean);

        Assert.AreEqual(0.3f, _settings.MusicVolume.CurrentValue);
        Assert.AreEqual(0.6f, _settings.SfxVolume.CurrentValue);
        Assert.AreEqual(Language.Korean, _localization.Language.CurrentValue);
        Assert.AreEqual((0.5f, 0.3f, 0.6f, Language.Korean), _view.Drawn);
    }

    [Test]
    public void Controls_AreAppliedAndRedrawn()
    {
        Assert.AreEqual((1f, false, 70f, true), _view.DrawnControls);

        _view.Sensitivities.OnNext(1.5f);
        _view.Inverts.OnNext(true);
        _view.Fovs.OnNext(85f);
        _view.Shakes.OnNext(false);

        Assert.AreEqual((1.5f, true, 85f, false), _view.DrawnControls);
    }

    [Test]
    public void Reset_RestoresDefaults_ButKeepsLanguage()
    {
        _view.Master.OnNext(0.2f);
        _view.Sensitivities.OnNext(2f);
        _view.Limits.OnNext(120);
        _view.Languages.OnNext(Language.Korean);

        _view.Resets.OnNext(Unit.Default);

        Assert.AreEqual((1f, 1f, 1f, Language.Korean), _view.Drawn);
        Assert.AreEqual((1f, false, 70f, true), _view.DrawnControls);
        Assert.AreEqual(FrameRatePolicy.DEFAULT_LIMIT, _view.DrawnGraphics.Item1);
    }
}
