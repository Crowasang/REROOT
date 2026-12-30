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
    private readonly ILearnedControls _learned;
    private readonly ITeamMoney _teamMoney;
    private readonly IUpgradeService _upgrades;
    private readonly UpgradeCatalog _catalog;
    private readonly SerialDisposable _playerSubscription = new();
    private readonly CompositeDisposable _disposables = new();

    public QuestPresenter(IQuestBarView _view, ITutorial _tutorial, ICoopRun _run, ILocalPlayer _localPlayer, ILoadingGate _loadingGate,
        ILearnedControls _learned, ITeamMoney _teamMoney, IUpgradeService _upgrades, UpgradeCatalog _catalog)
    {
        this._view = _view;
        this._tutorial = _tutorial;
        this._run = _run;
        this._localPlayer = _localPlayer;
        this._loadingGate = _loadingGate;
        this._learned = _learned;
        this._teamMoney = _teamMoney;
        this._upgrades = _upgrades;
        this._catalog = _catalog;
    }

    /// <summary>퀘스트 칸을 보여도 되는 때인지.</summary>
    public static bool IsVisible(bool _hasPlayer, bool _isLoading, CoopRunState _state)
    {
        return _hasPlayer && !_isLoading && _state != CoopRunState.Planting && _state != CoopRunState.Ended;
    }

    public void Start()
    {
        _localPlayer.Player.Subscribe(WatchPlayer).AddTo(_disposables);

        // 씨앗이 생기거나 강화 단계가 바뀔 때마다 다시 본다.
        Observable<bool> _needsSeedUpgrade = _teamMoney.Seeds
            .CombineLatest(_upgrades.OnLevelChanged.AsUnitObservable().Prepend(Unit.Default), (_seeds, _) => _seeds)
            .Select(_seeds => QuestGuide.NeedsSeedUpgrade(_seeds, _catalog.Upgrades, _upgrades));

        // 이번 판에서 처음 띄우는 동안에는 계속 보여야 하므로, 전에 봤는지는 시작할 때 한 번만 읽는다.
        bool _hasSeenMapHintBefore = _learned.HasSeenMapHint;

        Observable.CombineLatest(_tutorial.StepIndex, _tutorial.Progress, _run.State, _localPlayer.Player, _loadingGate.IsVisible, _learned.HasMoved, _learned.HasSwung, _needsSeedUpgrade, _learned.HasOpenedMap,
                (_step, _progress, _state, _player, _isLoading, _moved, _swung, _needsSeed, _openedMap) =>
                    IsVisible(_player != null, _isLoading, _state) ? QuestGuide.Pick(_moved, _swung, _tutorial.Steps, _step, _progress, _needsSeed, QuestGuide.NeedsMap(_openedMap, _hasSeenMapHintBefore)) : null)
            .Subscribe(Draw)
            .AddTo(_disposables);

        _tutorial.OnRewarded
            .Subscribe(_view.ShowReward)
            .AddTo(_disposables);
    }

    // 내가 처음 움직이고 처음 휘두르면 익힌 것으로 저장해 다시 알려 주지 않는다. 로딩 화면 뒤에서 누른 것은 안내를 본 게 아니라서 세지 않는다.
    private void WatchPlayer(CoopPlayer _player)
    {
        _playerSubscription.Disposable = _player == null
            ? null
            : Disposable.Combine(
                _player.Movement.OnMoveInput.Where(_ => !_loadingGate.IsVisible.CurrentValue).Subscribe(_ => _learned.MarkMoved()),
                _player.Attack.OnSwing.Where(_ => !_loadingGate.IsVisible.CurrentValue).Subscribe(_ => _learned.MarkSwung()));
    }

    private void Draw(Quest? _quest)
    {
        if (_quest.HasValue)
        {
            if (_quest.Value.Key == QuestKey.Map)
            {
                _learned.MarkMapHintSeen();
            }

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
    }
}
