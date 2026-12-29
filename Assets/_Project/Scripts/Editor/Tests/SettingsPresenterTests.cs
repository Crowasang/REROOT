using NUnit.Framework;
using R3;

// 설정 창: 처음엔 숨기고 지금 값을 그리며, 슬라이더·언어는 설정에 반영하고, 닫기는 창을 숨긴다(메인 화면·ESC 메뉴 공용).
public class SettingsPresenterTests
{
    private sealed class FakeSettings : ISettingsService
    {
        public readonly ReactiveProperty<float> Music = new(1f);
        public readonly ReactiveProperty<float> Sfx = new(1f);

        public ReadOnlyReactiveProperty<float> MusicVolume => Music;
        public ReadOnlyReactiveProperty<float> SfxVolume => Sfx;

        public readonly ReactiveProperty<int> Limit = new(60);
        public readonly ReactiveProperty<GraphicsQuality> Graphics = new(GraphicsQuality.High);
        public ReadOnlyReactiveProperty<int> FrameLimit => Limit;
        public ReadOnlyReactiveProperty<GraphicsQuality> Quality => Graphics;

        public void SetFrameLimit(int _limit) => Limit.Value = _limit;

        public void SetQuality(GraphicsQuality _quality) => Graphics.Value = _quality;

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

    private FakeSettingsView _view;
    private FakeSettings _settings;
    private FakeLocalization _localization;
    private SettingsPresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _view = new FakeSettingsView { IsShown = true };
        _settings = new FakeSettings();
        _localization = new FakeLocalization();
        _presenter = new SettingsPresenter(_view, _settings, _localization);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
    }

    [Test]
    public void Start_HidesAndDrawsCurrentValues()
    {
        Assert.IsFalse(_view.IsShown);
        Assert.AreEqual((1f, 1f, Language.English), _view.Drawn);
    }

    [Test]
    public void Graphics_AreAppliedAndRedrawn()
    {
        Assert.AreEqual((60, GraphicsQuality.High), _view.DrawnGraphics);

        _view.Limits.OnNext(FrameRatePolicy.MONITOR);
        _view.Qualities.OnNext(GraphicsQuality.Low);

        Assert.AreEqual(FrameRatePolicy.MONITOR, _settings.FrameLimit.CurrentValue);
        Assert.AreEqual((FrameRatePolicy.MONITOR, GraphicsQuality.Low), _view.DrawnGraphics);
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
        _view.Music.OnNext(0.3f);
        _view.Sfx.OnNext(0.6f);
        _view.Languages.OnNext(Language.Korean);

        Assert.AreEqual(0.3f, _settings.MusicVolume.CurrentValue);
        Assert.AreEqual(0.6f, _settings.SfxVolume.CurrentValue);
        Assert.AreEqual(Language.Korean, _localization.Language.CurrentValue);
        Assert.AreEqual((0.3f, 0.6f, Language.Korean), _view.Drawn);
    }
}
