using System;
using R3;
using VContainer.Unity;

// 화면 위 퀘스트 칸을 잇는다. 무엇을 보일지는 QuestGuide가 고르고, 팀 튜토리얼 단계를 끝내면 보상(+N)을 잠깐 띄운다.
// 내 플레이어가 없거나, 로딩 중이거나, 엔딩 연출·크레딧 중이면 숨긴다.
public sealed class QuestPresenter : IStartable, IDisposable
{
    private readonly IQuestBarView _view;
    private readonly ITutorial _tutorial;
    private readonly ICoopRun _run;
    private readonly ILocalPlayer _localPlayer;
    private readonly ILoadingGate _loadingGate;
    private readonly ReactiveProperty<bool> _hasMoved = new(false);
    private readonly ReactiveProperty<bool> _hasSwung = new(false);
    private readonly SerialDisposable _playerSubscription = new();
    private readonly CompositeDisposable _disposables = new();

    public QuestPresenter(IQuestBarView _view, ITutorial _tutorial, ICoopRun _run, ILocalPlayer _localPlayer, ILoadingGate _loadingGate)
    {
        this._view = _view;
        this._tutorial = _tutorial;
        this._run = _run;
        this._localPlayer = _localPlayer;
        this._loadingGate = _loadingGate;
    }

    /// <summary>퀘스트 칸을 보여도 되는 때인지.</summary>
    public static bool IsVisible(bool _hasPlayer, bool _isLoading, CoopRunState _state)
    {
        return _hasPlayer && !_isLoading && _state != CoopRunState.Planting && _state != CoopRunState.Ended;
    }

    public void Start()
    {
        _localPlayer.Player.Subscribe(WatchPlayer).AddTo(_disposables);

        Observable.CombineLatest(_tutorial.StepIndex, _tutorial.Progress, _run.State, _localPlayer.Player, _loadingGate.IsVisible, _hasMoved, _hasSwung,
                (_step, _progress, _state, _player, _isLoading, _moved, _swung) =>
                    IsVisible(_player != null, _isLoading, _state) ? QuestGuide.Pick(_moved, _swung, _tutorial.Steps, _step, _progress) : null)
            .Subscribe(Draw)
            .AddTo(_disposables);

        _tutorial.OnRewarded
            .Subscribe(_view.ShowReward)
            .AddTo(_disposables);
    }

    // 내가 처음 움직이고 처음 휘두르는 것만 본다. 로딩 화면 뒤에서 누른 것은 안내를 본 게 아니라서 세지 않는다.
    private void WatchPlayer(CoopPlayer _player)
    {
        _playerSubscription.Disposable = _player == null
            ? null
            : Disposable.Combine(
                _player.Movement.OnMoveInput.Where(_ => !_loadingGate.IsVisible.CurrentValue).Subscribe(_ => _hasMoved.Value = true),
                _player.Attack.OnSwing.Where(_ => !_loadingGate.IsVisible.CurrentValue).Subscribe(_ => _hasSwung.Value = true));
    }

    private void Draw(Quest? _quest)
    {
        if (_quest.HasValue)
        {
            _view.Show(_quest.Value);
        }
        else
        {
            _view.Hide();
        }
    }

    public void Dispose()
    {
        _disposables.Dispose();
        _playerSubscription.Dispose();
        _hasMoved.Dispose();
        _hasSwung.Dispose();
    }
}
