using System;
using R3;
using UnityEngine;
using VContainer.Unity;

// 늘 떠 있는 화면(HUD, 일시정지 창, 대미지 숫자)과 시스템을 잇는 일만 맡는다.
// 게임 단계에 딸린 화면(결과, 강화 등)은 그 단계의 상태 클래스가 직접 열고 닫는다.
public sealed class UIManager : IStartable, IDisposable
{
    private readonly IHudView _hud;
    private readonly IPauseView _pauseView;
    private readonly ISessionService _session;
    private readonly IPauseService _pause;
    private readonly ISessionTimer _timer;
    private readonly IWallet _wallet;
    private readonly IPlayerSpawner _playerSpawner;
    private readonly IDamageNumberView _damageNumbers;
    private readonly ISettingsService _settings;
    private readonly ILocalizationService _localization;
    private readonly CompositeDisposable _disposables = new();

    public UIManager(
        IHudView _hud,
        IPauseView _pauseView,
        ISessionService _session,
        IPauseService _pause,
        ISessionTimer _timer,
        IWallet _wallet,
        IPlayerSpawner _playerSpawner,
        IDamageNumberView _damageNumbers,
        ISettingsService _settings,
        ILocalizationService _localization)
    {
        this._hud = _hud;
        this._pauseView = _pauseView;
        this._session = _session;
        this._pause = _pause;
        this._timer = _timer;
        this._wallet = _wallet;
        this._playerSpawner = _playerSpawner;
        this._damageNumbers = _damageNumbers;
        this._settings = _settings;
        this._localization = _localization;
    }

    public void Start()
    {
        _pauseView.Hide();

        BindHud();
        BindPause();
        BindDamageNumbers();
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    private void BindHud()
    {
        _timer.Remaining
            .Subscribe(_remaining => _hud.SetTime(
                _timer.Duration > 0f ? _remaining / _timer.Duration : 0f,
                Mathf.CeilToInt(_remaining)))
            .AddTo(_disposables);

        _wallet.Wood.Subscribe(_hud.SetWood).AddTo(_disposables);
        _hud.OnPauseClicked.Subscribe(_ => _pause.Pause()).AddTo(_disposables);

        // 결과·강화 화면에는 그 화면의 제목과 재화가 있으므로 HUD는 세션 중에만 보인다.
        _session.IsActive
            .Subscribe(_isActive =>
            {
                if (_isActive)
                {
                    _hud.Show();
                }
                else
                {
                    _hud.Hide();
                }
            })
            .AddTo(_disposables);
    }

    // 플레이어는 UIManager보다 늦게 생길 수 있으므로, 플레이어가 바뀔 때마다 그 플레이어의 타격으로 갈아탄다.
    private void BindDamageNumbers()
    {
        _playerSpawner.Player
            .Select(_player => _player != null ? _player.OnDamageDealt : Observable.Empty<DamageHit>())
            .Switch()
            .Subscribe(_hit => _damageNumbers.Show(_hit.Position, _hit.Amount, _hit.IsCritical))
            .AddTo(_disposables);
    }

    private void BindPause()
    {
        _pause.IsPaused
            .Subscribe(_isPaused =>
            {
                if (_isPaused)
                {
                    _pauseView.Show();
                }
                else
                {
                    _pauseView.Hide();
                }
            })
            .AddTo(_disposables);

        _pauseView.OnResume.Subscribe(_ => _pause.Resume()).AddTo(_disposables);
        _pauseView.OnLeave.Subscribe(_ => _session.EndSession(SessionEndReason.Left)).AddTo(_disposables);

        // 설정: 지금 값을 창에 그리고, 슬라이더·언어 버튼을 설정에 반영한다.
        Observable.CombineLatest(_settings.MusicVolume, _settings.SfxVolume, _localization.Language, (_music, _sfx, _language) => (_music, _sfx, _language))
            .Subscribe(_value => _pauseView.SetSettings(_value._music, _value._sfx, _value._language))
            .AddTo(_disposables);
        _pauseView.OnMusicVolumeChanged.Subscribe(_settings.SetMusicVolume).AddTo(_disposables);
        _pauseView.OnSfxVolumeChanged.Subscribe(_settings.SetSfxVolume).AddTo(_disposables);
        _pauseView.OnLanguagePicked.Subscribe(_localization.SetLanguage).AddTo(_disposables);
    }
}
