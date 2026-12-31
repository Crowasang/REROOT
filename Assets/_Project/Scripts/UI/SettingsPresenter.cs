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

        Observable.CombineLatest(_settings.MasterVolume, _settings.MusicVolume, _settings.SfxVolume, _localization.Language,
                (_master, _music, _sfx, _language) => (_master, _music, _sfx, _language))
            .Subscribe(_value => _view.SetSettings(_value._master, _value._music, _value._sfx, _value._language))
            .AddTo(_disposables);
        Observable.CombineLatest(_settings.FrameLimit, _settings.Quality, _settings.IsFullscreen, (_limit, _quality, _isFullscreen) => (_limit, _quality, _isFullscreen))
            .Subscribe(_value => _view.SetGraphics(_value._limit, _value._quality, _value._isFullscreen))
            .AddTo(_disposables);
        Observable.CombineLatest(_settings.MouseSensitivity, _settings.IsLookInverted, _settings.FieldOfView, _settings.HasScreenShake,
                (_sensitivity, _isInverted, _fov, _hasShake) => (_sensitivity, _isInverted, _fov, _hasShake))
            .Subscribe(_value => _view.SetControls(_value._sensitivity, _value._isInverted, _value._fov, _value._hasShake))
            .AddTo(_disposables);
        Observable.CombineLatest(_settings.IsChopToggle, _settings.IsMutedInBackground, _settings.Brightness, (_isToggle, _isMuted, _brightness) => (_isToggle, _isMuted, _brightness))
            .Subscribe(_value => _view.SetOptions(_value._isToggle, _value._isMuted, _value._brightness))
            .AddTo(_disposables);
        _view.OnChopTogglePicked.Subscribe(_settings.SetChopToggle).AddTo(_disposables);
        _view.OnBackgroundMutePicked.Subscribe(_settings.SetMutedInBackground).AddTo(_disposables);
        _view.OnBrightnessChanged.Subscribe(_settings.SetBrightness).AddTo(_disposables);
        _view.OnFullscreenPicked.Subscribe(_settings.SetFullscreen).AddTo(_disposables);
        _view.OnMouseSensitivityChanged.Subscribe(_settings.SetMouseSensitivity).AddTo(_disposables);
        _view.OnInvertLookPicked.Subscribe(_settings.SetLookInverted).AddTo(_disposables);
        _view.OnFieldOfViewChanged.Subscribe(_settings.SetFieldOfView).AddTo(_disposables);
        _view.OnScreenShakePicked.Subscribe(_settings.SetScreenShake).AddTo(_disposables);
        _view.OnResetClicked.Subscribe(_ => _settings.ResetToDefaults()).AddTo(_disposables);
        _view.OnMasterVolumeChanged.Subscribe(_settings.SetMasterVolume).AddTo(_disposables);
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
