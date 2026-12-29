using System;
using R3;
using VContainer.Unity;

// 설정 창(ISettingsView)과 설정·언어 서비스를 잇는다. 메인 화면과 협동 ESC 메뉴가 같이 쓴다.
// 처음엔 숨기고, 지금 값을 그리며, 슬라이더·언어 버튼을 서비스에 반영하고(저장은 서비스가), 닫기는 창을 숨긴다.
// 여는 것은 각 화면(TitlePresenter, LeavePresenter)이 view.Show()로 한다.
public sealed class SettingsPresenter : IStartable, IDisposable
{
    private readonly ISettingsView _view;
    private readonly ISettingsService _settings;
    private readonly ILocalizationService _localization;
    private readonly CompositeDisposable _disposables = new();

    public SettingsPresenter(ISettingsView _view, ISettingsService _settings, ILocalizationService _localization)
    {
        this._view = _view;
        this._settings = _settings;
        this._localization = _localization;
    }

    public void Start()
    {
        _view.Hide();

        Observable.CombineLatest(_settings.MusicVolume, _settings.SfxVolume, _localization.Language, (_music, _sfx, _language) => (_music, _sfx, _language))
            .Subscribe(_value => _view.SetSettings(_value._music, _value._sfx, _value._language))
            .AddTo(_disposables);
        Observable.CombineLatest(_settings.FrameLimit, _settings.Quality, (_limit, _quality) => (_limit, _quality))
            .Subscribe(_value => _view.SetGraphics(_value._limit, _value._quality))
            .AddTo(_disposables);
        _view.OnFrameLimitPicked.Subscribe(_settings.SetFrameLimit).AddTo(_disposables);
        _view.OnQualityPicked.Subscribe(_settings.SetQuality).AddTo(_disposables);
        _view.OnMusicVolumeChanged.Subscribe(_settings.SetMusicVolume).AddTo(_disposables);
        _view.OnSfxVolumeChanged.Subscribe(_settings.SetSfxVolume).AddTo(_disposables);
        _view.OnLanguagePicked.Subscribe(_localization.SetLanguage).AddTo(_disposables);
        _view.OnCloseClicked.Subscribe(_ => _view.Hide()).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
