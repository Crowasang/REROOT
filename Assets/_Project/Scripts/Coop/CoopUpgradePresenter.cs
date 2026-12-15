using System;
using R3;
using VContainer.Unity;

// 협동 강화창(Tab)과 팀 강화를 잇는다. 어디서든 Tab으로 열고 닫으며, 열려 있어도 게임은 멈추지 않는다(멀티).
// 열면 커서를 풀고, 닫기 버튼·Tab으로 닫으면 다시 잠근다. ESC로 닫으면 커서는 풀린 채로 둔다(ESC는 원래 커서를 푸는 키).
// 노드 상태는 팀 돈(ITeamMoney)과 이 컴퓨터의 협동 강화 레벨(IUpgradeService, 호스트 값으로 맞춰짐)로 그린다.
public sealed class CoopUpgradePresenter : IStartable, IDisposable
{
    private const double FOREST_PROGRESS_INTERVAL = 0.25;

    private readonly ICoopUpgradeView _view;
    private readonly IUpgradeService _upgrades;
    private readonly UpgradeCatalog _catalog;
    private readonly ITeamMoney _teamMoney;
    private readonly ITeamUpgrades _teamUpgrades;
    private readonly ILocalPlayer _localPlayer;
    private readonly ICoopCursor _cursor;
    private readonly ICoopRun _run;
    private readonly IForest _forest;
    private readonly CompositeDisposable _disposables = new();
    private bool _isOpen;

    public CoopUpgradePresenter(ICoopUpgradeView _view, IUpgradeService _upgrades, UpgradeCatalog _catalog, ITeamMoney _teamMoney,
        ITeamUpgrades _teamUpgrades, ILocalPlayer _localPlayer, ICoopCursor _cursor, ICoopRun _run, IForest _forest)
    {
        this._view = _view;
        this._upgrades = _upgrades;
        this._catalog = _catalog;
        this._teamMoney = _teamMoney;
        this._teamUpgrades = _teamUpgrades;
        this._localPlayer = _localPlayer;
        this._cursor = _cursor;
        this._run = _run;
        this._forest = _forest;
    }

    public void Start()
    {
        _view.Hide();

        _view.OnToggleRequested.Subscribe(_ => Toggle()).AddTo(_disposables);
        _view.OnCloseRequested.Subscribe(_ => Close(true)).AddTo(_disposables);
        // ESC로 닫으면 Tab으로 닫을 때처럼 커서를 다시 잠근다(안 그러면 커서가 창 밖으로 나간다).
        _view.OnCancelRequested.Subscribe(_ => Close(true)).AddTo(_disposables);
        _view.OnNodeClicked.Subscribe(_teamUpgrades.RequestPurchase).AddTo(_disposables);

        _teamUpgrades.OnPurchaseResult.Subscribe(HandlePurchaseResult).AddTo(_disposables);
        _upgrades.OnLevelChanged.Subscribe(_ => RefreshIfOpen()).AddTo(_disposables);
        _teamMoney.Money.Subscribe(_ => RefreshIfOpen()).AddTo(_disposables);
        _teamMoney.Seeds.Subscribe(_ => RefreshIfOpen()).AddTo(_disposables);

        // REROOT 카드: 비용·받을 씨앗이 바뀌면 다시 그리고, 확인하면 호스트에게 요청한다(서버가 다시 검사).
        _view.OnRerootConfirmed.Subscribe(_ => _run.RequestReroot()).AddTo(_disposables);
        _run.RerootCost.Subscribe(_ => RefreshIfOpen()).AddTo(_disposables);
        _run.SeedsPreview.Subscribe(_ => RefreshIfOpen()).AddTo(_disposables);
        _run.IsFinalForest.Subscribe(_ => RefreshIfOpen()).AddTo(_disposables);
        // REROOT 화면이 열리면 Tab 창은 숨기기만 한다. 커서 창 상태는 REROOT 화면이 이어받는다
        // (여기서 CloseWindow를 부르면 먼저 열린 REROOT 화면의 창 상태를 지울 수 있다).
        _run.State.Where(_state => _state == CoopRunState.Rerooting).Subscribe(_ => HideForReroot()).AddTo(_disposables);

        // 벤 나무 %: 후반엔 1초에 수만 그루가 쓰러지므로 모아서 0.25초마다 한 번만 그린다.
        Observable.Merge(_forest.OnTreeFelled.AsUnitObservable(), _forest.OnSpawned)
            .ThrottleLast(TimeSpan.FromSeconds(FOREST_PROGRESS_INTERVAL))
            .Subscribe(_ => RefreshForestProgressIfOpen()).AddTo(_disposables);

        // 나가거나 연결이 끊겨 내 플레이어가 없어지면 닫는다.
        _localPlayer.Player.Where(_player => _player == null).Subscribe(_ => Close(false)).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    private void Toggle()
    {
        if (_isOpen)
        {
            Close(true);
            return;
        }

        if (_localPlayer.Player.CurrentValue == null || _run.State.CurrentValue == CoopRunState.Rerooting)
        {
            return;
        }

        // 창을 먼저 켜야 노드가 깨어난 뒤(레벨 점 생성) 상태를 받는다.
        _isOpen = true;
        _view.Show();
        Refresh();
        _cursor.OpenWindow();
    }

    private void Close(bool _relockCursor)
    {
        if (!_isOpen)
        {
            return;
        }

        _isOpen = false;
        _view.Hide();
        _cursor.CloseWindow(_relockCursor);
    }

    private void HideForReroot()
    {
        if (!_isOpen)
        {
            return;
        }

        _isOpen = false;
        _view.Hide();
    }

    private void RefreshIfOpen()
    {
        if (_isOpen)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        long _money = _teamMoney.Money.CurrentValue;
        _view.SetMoney(_money);
        _view.SetForestProgress(_forest.FelledCount, _forest.TreeCount);
        int _prestigeCount = _run.PrestigeCount.CurrentValue;
        int _seeds = _teamMoney.Seeds.CurrentValue;
        _view.SetSeeds(_seeds);
        foreach (UpgradeData _upgrade in _catalog.Upgrades)
        {
            if (_upgrade == null)
            {
                continue;
            }

            // 씨앗 강화는 씨앗 탭에서 보기만 한다(사는 곳은 REROOT 화면). 살 수 있는지는 그 재화로 본다.
            long _balance = _upgrade.Currency == UpgradeCurrency.Seed ? _seeds : _money;
            long _nextCost = _upgrades.GetNextCost(_upgrade);
            bool _affordable = _nextCost >= 0 && _nextCost <= _balance;
            // 한 번 산 카드도 다 살 때까지 돈이 되면 다시 살 수 있게 보인다(전에는 1단계에서 버튼이 꺼졌다).
            UpgradeNodeState _state = UpgradeNodeStateResolver.ForCard(
                UpgradeNodeStateResolver.Resolve(_upgrades, _upgrade, _balance, _prestigeCount), _affordable);
            _view.SetNode(_upgrade, _state, _upgrades.GetLevel(_upgrade), _nextCost, _affordable);
        }

        long _cost = _run.RerootCost.CurrentValue;
        bool _isFinal = _run.IsFinalForest.CurrentValue;
        bool _canAfford = !_isFinal && _run.State.CurrentValue == CoopRunState.Playing && _money >= _cost;
        _view.SetReroot(_cost, _run.SeedsPreview.CurrentValue, _canAfford, _run.IsHost, _isFinal);
    }

    private void RefreshForestProgressIfOpen()
    {
        if (_isOpen)
        {
            _view.SetForestProgress(_forest.FelledCount, _forest.TreeCount);
        }
    }

    private void HandlePurchaseResult(UpgradePurchaseResult _result)
    {
        if (_result.IsSuccess)
        {
            _view.PlayPurchased(_result.Upgrade);
        }
        else
        {
            _view.PlayRejected(_result.Upgrade);
        }
    }
}
