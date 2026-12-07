using System;
using R3;
using VContainer.Unity;

// REROOT 화면과 판 흐름·씨앗 강화를 잇는다. 판 상태가 Rerooting이고 내 플레이어가 있으면 모두에게 열고(커서 풀기),
// 다음 판이 시작되면 닫고 다시 잠근다. REROOT 화면 중에 들어온 참가자도 처음부터 열린 화면을 본다.
// 씨앗 강화(UpgradeCurrency.Seed)만 팀 씨앗으로 그리고, 누구나 살 수 있다. Start는 호스트에게만 보인다(서버도 다시 검사).
public sealed class RerootPresenter : IStartable, IDisposable
{
    private readonly IRerootView _view;
    private readonly ICoopRun _run;
    private readonly IUpgradeService _upgrades;
    private readonly UpgradeCatalog _catalog;
    private readonly ITeamMoney _teamMoney;
    private readonly ITeamUpgrades _teamUpgrades;
    private readonly ICoopCursor _cursor;
    private readonly ILocalPlayer _localPlayer;
    private readonly CompositeDisposable _disposables = new();
    private bool _isShown;

    public RerootPresenter(IRerootView _view, ICoopRun _run, IUpgradeService _upgrades, UpgradeCatalog _catalog, ITeamMoney _teamMoney,
        ITeamUpgrades _teamUpgrades, ICoopCursor _cursor, ILocalPlayer _localPlayer)
    {
        this._view = _view;
        this._run = _run;
        this._upgrades = _upgrades;
        this._catalog = _catalog;
        this._teamMoney = _teamMoney;
        this._teamUpgrades = _teamUpgrades;
        this._cursor = _cursor;
        this._localPlayer = _localPlayer;
    }

    public void Start()
    {
        _view.Hide();

        _view.OnNodeClicked.Subscribe(_teamUpgrades.RequestPurchase).AddTo(_disposables);
        _view.OnStartClicked.Subscribe(_ => _run.RequestStartRun()).AddTo(_disposables);
        _teamUpgrades.OnPurchaseResult.Subscribe(HandlePurchaseResult).AddTo(_disposables);

        _teamMoney.Seeds.Subscribe(_ => RefreshIfShown()).AddTo(_disposables);
        _upgrades.OnLevelChanged.Subscribe(_ => RefreshIfShown()).AddTo(_disposables);
        _run.LastSeedsGained.Subscribe(_ => RefreshIfShown()).AddTo(_disposables);
        _run.PrestigeCount.Subscribe(_ => RefreshIfShown()).AddTo(_disposables);

        _run.State
            .CombineLatest(_localPlayer.Player, (_state, _player) => (_state, _hasPlayer: _player != null))
            .Subscribe(_value => Apply(_value._state == CoopRunState.Rerooting && _value._hasPlayer, _value._hasPlayer))
            .AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    private void Apply(bool _shouldShow, bool _hasPlayer)
    {
        if (_shouldShow == _isShown)
        {
            return;
        }

        _isShown = _shouldShow;
        if (_shouldShow)
        {
            // 창을 먼저 켜야 노드가 깨어난 뒤 상태를 받는다.
            _view.Show();
            Refresh();
            // 참가자는 이 화면을 스스로 닫을 수 없으므로, ESC 메뉴(나가기·설정·참가 코드)는 그 위에서 계속 열 수 있게 한다.
            _cursor.OpenFixedWindow();
            return;
        }

        _view.Hide();
        // 내 플레이어가 없어져서 닫을 때는 잠그지 않는다(로비 화면으로 돌아간다).
        _cursor.CloseWindow(_hasPlayer);
    }

    private void RefreshIfShown()
    {
        if (_isShown)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        int _seeds = _teamMoney.Seeds.CurrentValue;
        int _prestigeCount = _run.PrestigeCount.CurrentValue;
        _view.SetSeeds(_seeds);
        _view.SetSeedsGained(_run.LastSeedsGained.CurrentValue);
        _view.SetPrestigeCount(_prestigeCount);
        _view.SetHostControls(_run.IsHost);

        foreach (UpgradeData _upgrade in _catalog.Upgrades)
        {
            if (_upgrade == null || _upgrade.Currency != UpgradeCurrency.Seed)
            {
                continue;
            }

            UpgradeNodeState _state = UpgradeNodeStateResolver.Resolve(_upgrades, _upgrade, _seeds, _prestigeCount);
            _view.SetNode(_upgrade, _state, _upgrades.GetLevel(_upgrade), _upgrades.GetNextCost(_upgrade));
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
