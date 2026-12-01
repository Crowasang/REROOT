using System;
using R3;
using VContainer.Unity;

// 플레이어 조작을 켤지 끌지만 맡는다: 플레이어가 있고, 세션 중이고, 멈춰 있지 않을 때만 켠다.
// 카메라 휠 줌도 같은 조건으로 켠다(강화 화면에서 휠을 굴려도 숲 카메라가 움직이지 않게).
// 세션·일시정지 매니저가 플레이어를 직접 건드리지 않아도 되게 하는 연결 고리다.
public sealed class PlayerControlManager : IStartable, IDisposable
{
    private readonly IPlayerSpawner _playerSpawner;
    private readonly ISessionService _session;
    private readonly IPauseService _pause;
    private readonly ICameraController _camera;
    private readonly CompositeDisposable _disposables = new();

    public PlayerControlManager(IPlayerSpawner _playerSpawner, ISessionService _session, IPauseService _pause, ICameraController _camera)
    {
        this._playerSpawner = _playerSpawner;
        this._session = _session;
        this._pause = _pause;
        this._camera = _camera;
    }

    public void Start()
    {
        Observable.CombineLatest(
                _playerSpawner.Player,
                _session.IsActive,
                _pause.IsPaused,
                (_player, _isActive, _isPaused) => (player: _player, canControl: _isActive && !_isPaused))
            .Subscribe(_state =>
            {
                _state.player?.SetControlEnabled(_state.canControl);
                _camera.SetZoomEnabled(_state.canControl);
            })
            .AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
