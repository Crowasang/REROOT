using System;
using R3;
using VContainer.Unity;

// 게임에서 일어나는 일에 맞춰 어떤 소리를 낼지만 정한다. 소리를 실제로 내는 건 IAudioService.
// 새 소리를 붙일 때는 이벤트를 하나 더 구독하면 되고, 다른 시스템 코드는 건드리지 않는다.
public sealed class AudioManager : IStartable, IDisposable
{
    private readonly IAudioService _audio;
    private readonly IPlayerSpawner _playerSpawner;
    private readonly IForest _forest;
    private readonly ISessionService _session;
    private readonly IPauseService _pause;
    private readonly IHudView _hud;
    private readonly IPauseView _pauseView;
    private readonly ISessionEndView _sessionEndView;
    private readonly IUpgradeService _upgrades;
    private readonly IUpgradeTreeView _upgradeTreeView;
    private readonly ISettingsService _settings;
    private readonly CompositeDisposable _disposables = new();

    public AudioManager(
        IAudioService _audio,
        IPlayerSpawner _playerSpawner,
        IForest _forest,
        ISessionService _session,
        IPauseService _pause,
        IHudView _hud,
        IPauseView _pauseView,
        ISessionEndView _sessionEndView,
        IUpgradeService _upgrades,
        IUpgradeTreeView _upgradeTreeView,
        ISettingsService _settings)
    {
        this._settings = _settings;
        this._upgrades = _upgrades;
        this._upgradeTreeView = _upgradeTreeView;
        this._audio = _audio;
        this._playerSpawner = _playerSpawner;
        this._forest = _forest;
        this._session = _session;
        this._pause = _pause;
        this._hud = _hud;
        this._pauseView = _pauseView;
        this._sessionEndView = _sessionEndView;
    }

    public void Start()
    {
        BindGameplay();
        BindSession();
        BindUi();

        // 설정 창의 볼륨을 소리에 바로 적용한다(불러온 값 포함).
        _settings.MusicVolume.Subscribe(_audio.SetMusicVolume).AddTo(_disposables);
        _settings.SfxVolume.Subscribe(_audio.SetSfxVolume).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    private void BindGameplay()
    {
        // 플레이어는 나중에 만들어지므로, 만들어질 때마다 그 플레이어의 휘두르기를 구독한다.
        _playerSpawner.Player
            .Where(_player => _player != null)
            .Select(_player => _player.OnSwing)
            .Switch()
            .Subscribe(_ => _audio.PlaySfx(SoundId.Swing))
            .AddTo(_disposables);

        _forest.OnTreeHit
            .Subscribe(_tree => _audio.PlaySfx(_tree.IsFelled ? SoundId.TreeFall : SoundId.Chop))
            .AddTo(_disposables);

        // 쓰러지는 연출이 끝나고 재화가 들어오는 순간
        _forest.OnTreeFelled
            .Where(_ => _session.IsActive.CurrentValue)
            .Subscribe(_ => _audio.PlaySfx(SoundId.Reward))
            .AddTo(_disposables);
    }

    private void BindSession()
    {
        _session.OnStarted.Subscribe(_ => _audio.PlayMusic(MusicId.Forest)).AddTo(_disposables);

        _session.OnEnded
            .Subscribe(_result =>
            {
                switch (_result.Reason)
                {
                    case SessionEndReason.TimeUp:
                        _audio.PlaySfx(SoundId.TimeUp);
                        break;
                    case SessionEndReason.Cleared:
                        _audio.PlaySfx(SoundId.Cleared);
                        break;
                }
            })
            .AddTo(_disposables);

        _pause.IsPaused.Subscribe(_audio.SetMusicDucked).AddTo(_disposables);
    }

    private void BindUi()
    {
        Observable.Merge(
                _hud.OnPauseClicked,
                _pauseView.OnResume,
                _pauseView.OnLeave,
                _sessionEndView.OnContinue,
                _upgradeTreeView.OnStartClicked,
                _upgradeTreeView.OnEndingConfirmed,
                _upgradeTreeView.OnEndingCanceled)
            .Subscribe(_ => _audio.PlaySfx(SoundId.UiClick))
            .AddTo(_disposables);

        // 강화를 산 순간(불러오기 때의 알림은 이 씬이 뜨기 전에 끝나서 소리가 나지 않는다)
        _upgrades.OnLevelChanged.Subscribe(_ => _audio.PlaySfx(SoundId.UpgradeBuy)).AddTo(_disposables);
    }
}
