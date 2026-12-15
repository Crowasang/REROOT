using System;
using R3;
using VContainer.Unity;

// 팀 튜토리얼과 HUD 오른쪽 위 칸을 잇는다. 지금 단계·진행·보상을 보이고, 단계를 끝내면 보상(+N)을 잠깐 띄운다.
// 내 플레이어가 없거나, 다 끝났거나, 엔딩 연출·크레딧 중이면 숨긴다.
public sealed class TutorialPresenter : IStartable, IDisposable
{
    private readonly ICoopHudView _view;
    private readonly ITutorial _tutorial;
    private readonly ICoopRun _run;
    private readonly ILocalPlayer _localPlayer;
    private readonly CompositeDisposable _disposables = new();

    public TutorialPresenter(ICoopHudView _view, ITutorial _tutorial, ICoopRun _run, ILocalPlayer _localPlayer)
    {
        this._view = _view;
        this._tutorial = _tutorial;
        this._run = _run;
        this._localPlayer = _localPlayer;
    }

    /// <summary>튜토리얼 칸을 보일지. 내 플레이어가 있고, 단계가 남았고, 엔딩 연출·크레딧(Planting·Ended) 중이 아닐 때만.</summary>
    public static bool IsVisible(bool _hasPlayer, int _stepIndex, int _stepCount, CoopRunState _state)
    {
        return _hasPlayer && _stepIndex < _stepCount && _state != CoopRunState.Planting && _state != CoopRunState.Ended;
    }

    public void Start()
    {
        Observable.CombineLatest(_tutorial.StepIndex, _tutorial.Progress, _run.State, _localPlayer.Player,
                (_step, _progress, _state, _player) => (_step, _progress, _state, _hasPlayer: _player != null))
            .Subscribe(_value => Draw(_value._step, _value._progress, _value._state, _value._hasPlayer))
            .AddTo(_disposables);

        _tutorial.OnRewarded
            .Subscribe(_reward => _view.ShowTutorialReward(_reward, _tutorial.StepIndex.CurrentValue >= _tutorial.Steps.Count))
            .AddTo(_disposables);
    }

    private void Draw(int _step, int _progress, CoopRunState _state, bool _hasPlayer)
    {
        int _count = _tutorial.Steps.Count;
        if (!IsVisible(_hasPlayer, _step, _count, _state))
        {
            _view.SetTutorial(false, 0, _count, null, 0, 0, 0);
            return;
        }

        TutorialStep _current = _tutorial.Steps[_step];
        _view.SetTutorial(true, _step + 1, _count, _current.Text, _progress, _current.Target, _current.Reward);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
