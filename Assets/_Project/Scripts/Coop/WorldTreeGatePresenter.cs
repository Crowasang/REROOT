using System;
using R3;
using VContainer.Unity;

// 숲을 다 베기 전에 내 플레이어가 세계수 안개 경계(북쪽 벽)에 다가가면 "남은 나무 N그루" 알림을 한 번 띄운다.
// 위치는 CheckSeconds마다 본다(매 프레임일 필요 없음). 막는 것은 숲 경계 벽(ForestBoundary/Wall_North)이 한다.
public sealed class WorldTreeGatePresenter : IStartable, IDisposable
{
    private readonly ILocalPlayer _localPlayer;
    private readonly IForest _forest;
    private readonly ICoopRun _run;
    private readonly WorldTreeSettings _settings;
    private readonly WorldTreeView _view;
    private readonly ICoopHudView _hud;
    private readonly WorldTreeGate _gate;
    private readonly CompositeDisposable _disposables = new();

    public WorldTreeGatePresenter(ILocalPlayer _localPlayer, IForest _forest, ICoopRun _run, WorldTreeSettings _settings, WorldTreeView _view, ICoopHudView _hud)
    {
        this._localPlayer = _localPlayer;
        this._forest = _forest;
        this._run = _run;
        this._settings = _settings;
        this._view = _view;
        this._hud = _hud;
        _gate = new WorldTreeGate(_settings.MistRadius, _settings.WarnDistance);
    }

    public void Start()
    {
        if (_view == null)
        {
            return;
        }

        Observable.Interval(TimeSpan.FromSeconds(_settings.CheckSeconds))
            .Subscribe(_ => Check())
            .AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    private void Check()
    {
        CoopPlayer _player = _localPlayer.Player.CurrentValue;
        if (_player == null)
        {
            return;
        }

        int _remaining = _forest.TreeCount - _forest.FelledCount;
        bool _isPlaying = _run.State.CurrentValue == CoopRunState.Playing;
        if (_gate.Check(_player.transform.position, _view.Position, _remaining, _isPlaying))
        {
            _hud.ShowGateNotice(_remaining);
        }
    }
}
