using System;
using R3;
using VContainer.Unity;

// 메인 화면과 설정 창을 잇는다. 협동 플레이는 접속 창(Host·참가 코드, ConnectPresenter)을 열고,
// 설정은 창을 열어 볼륨·언어를 바꾸며(값은 Root의 설정·언어 서비스가 저장), 종료는 게임을 끈다.
public sealed class TitlePresenter : IStartable, IDisposable
{
    private readonly ITitleView _view;
    private readonly ISettingsView _settingsView;
    private readonly ISettingsService _settings;
    private readonly ILocalizationService _localization;
    private readonly IConnectView _connectView;
    private readonly IApplicationQuitter _quitter;
    private readonly CompositeDisposable _disposables = new();

    public TitlePresenter(ITitleView _view, ISettingsView _settingsView, ISettingsService _settings, ILocalizationService _localization,
        IConnectView _connectView, IApplicationQuitter _quitter)
    {
        this._view = _view;
        this._settingsView = _settingsView;
        this._settings = _settings;
        this._localization = _localization;
        this._connectView = _connectView;
        this._quitter = _quitter;
    }

    public void Start()
    {
        _settingsView.Hide();

        _view.OnCoopClicked.Subscribe(_ =>
        {
            _connectView.ShowMessage(string.Empty);
            _connectView.Show();
        }).AddTo(_disposables);
        _view.OnSettingsClicked.Subscribe(_ => _settingsView.Show()).AddTo(_disposables);
        _view.OnQuitClicked.Subscribe(_ => _quitter.Quit()).AddTo(_disposables);

        // 설정: 지금 값을 창에 그리고, 슬라이더·언어 버튼을 설정에 반영한다.
        Observable.CombineLatest(_settings.MusicVolume, _settings.SfxVolume, _localization.Language, (_music, _sfx, _language) => (_music, _sfx, _language))
            .Subscribe(_value => _settingsView.SetSettings(_value._music, _value._sfx, _value._language))
            .AddTo(_disposables);
        _settingsView.OnMusicVolumeChanged.Subscribe(_settings.SetMusicVolume).AddTo(_disposables);
        _settingsView.OnSfxVolumeChanged.Subscribe(_settings.SetSfxVolume).AddTo(_disposables);
        _settingsView.OnLanguagePicked.Subscribe(_localization.SetLanguage).AddTo(_disposables);
        _settingsView.OnCloseClicked.Subscribe(_ => _settingsView.Hide()).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
