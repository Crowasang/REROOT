using System;
using R3;
using UnityEngine;
using VContainer.Unity;

// 협동 강화창(Tab)과 팀 강화를 잇는다. 어디서든 Tab으로 열고 닫으며, 열려 있어도 게임은 멈추지 않는다(멀티).
// 숲 지도(M)와는 하나만 켜진다: M을 누르면 강화창은 커서를 건드리지 않고 조용히 닫힌다(커서는 지도가 이어 쓴다).
// 열면 커서를 풀고, 닫기 버튼·Tab으로 닫으면 다시 잠근다. ESC로 닫으면 커서는 풀린 채로 둔다(ESC는 원래 커서를 푸는 키).
// 노드 상태는 팀 돈(ITeamMoney)과 이 컴퓨터의 협동 강화 레벨(IUpgradeService, 호스트 값으로 맞춰짐)로 그린다.
public sealed class CoopUpgradePresenter : IStartable, IEffectWarmup, IDisposable
{
    private const double FOREST_PROGRESS_INTERVAL = 0.25;
    private const double MONEY_REFRESH_INTERVAL = 0.25;
    // 켜 둔 창이 한 번 그려질 때까지 기다리는 프레임 수
    private const int WARM_FRAMES = 3;

    private readonly ICoopUpgradeView _view;
    private readonly IForestMapView _mapView;
    private readonly IUpgradeService _upgrades;
    private readonly UpgradeCatalog _catalog;
    private readonly ITeamMoney _teamMoney;
    private readonly ITeamUpgrades _teamUpgrades;
    private readonly ILocalPlayer _localPlayer;
    private readonly ICoopCursor _cursor;
    private readonly IRelics _relics;
    private readonly ICoopRun _run;
    private readonly CoopSettings _settings;
    private readonly CompositeDisposable _disposables = new();
    private bool _isOpen;

    public CoopUpgradePresenter(ICoopUpgradeView _view, IForestMapView _mapView, IUpgradeService _upgrades, UpgradeCatalog _catalog, ITeamMoney _teamMoney,
        ITeamUpgrades _teamUpgrades, ILocalPlayer _localPlayer, ICoopCursor _cursor, IRelics _relics, ICoopRun _run, CoopSettings _settings)
    {
        this._view = _view;
        this._mapView = _mapView;
        this._upgrades = _upgrades;
        this._catalog = _catalog;
        this._teamMoney = _teamMoney;
        this._teamUpgrades = _teamUpgrades;
        this._localPlayer = _localPlayer;
        this._cursor = _cursor;
        this._relics = _relics;
        this._run = _run;
        this._settings = _settings;
    }

    public void Start()
    {
        _view.Hide();

        _view.OnToggleRequested.Subscribe(_ => Toggle()).AddTo(_disposables);
        _view.OnCloseRequested.Subscribe(_ => Close(true)).AddTo(_disposables);
        // ESC로 닫으면 Tab으로 닫을 때처럼 커서를 다시 잠근다(안 그러면 커서가 창 밖으로 나간다).
        _view.OnCancelRequested.Subscribe(_ => Close(true)).AddTo(_disposables);
        _mapView.OnToggleRequested.Subscribe(_ => HideForOtherWindow()).AddTo(_disposables);
        _view.OnNodeClicked.Subscribe(_teamUpgrades.RequestPurchase).AddTo(_disposables);

        _teamUpgrades.OnPurchaseResult.Subscribe(HandlePurchaseResult).AddTo(_disposables);
        _upgrades.OnLevelChanged.Subscribe(_ => RefreshIfOpen()).AddTo(_disposables);
        // 분쇄기가 갈 때는 골드가 1초에 30번 바뀐다. 처음은 바로, 그 뒤로는 모아서 그린다(산 것은 OnLevelChanged로 바로 그린다).
        _teamMoney.Money.Where(_ => _isOpen)
            .ThrottleFirstLast(TimeSpan.FromSeconds(MONEY_REFRESH_INTERVAL))
            .Subscribe(_ => RefreshIfOpen()).AddTo(_disposables);
        _teamMoney.Seeds.Subscribe(_ => RefreshIfOpen()).AddTo(_disposables);

        // 유물을 찾으면 유물 수 조건이 걸린 씨앗 강화가 열린다.
        _relics.Found.Subscribe(_ => RefreshIfOpen()).AddTo(_disposables);

        // 벤 나무(세계수까지 100만 그루 목표, HUD와 같은 수): 후반엔 1초에 수만 그루가 쓰러지므로 모아서 0.25초마다 한 번만 그린다.
        _run.TreesFelled
            .ThrottleLast(TimeSpan.FromSeconds(FOREST_PROGRESS_INTERVAL))
            .Subscribe(_ => RefreshForestProgressIfOpen()).AddTo(_disposables);

        // 엔딩 연출·크레딧·엔딩 창 동안은 닫고 열지 않는다.
        _cursor.AreWindowsBlocked.Where(_isBlocked => _isBlocked).Subscribe(_ => Close(true)).AddTo(_disposables);

        // 나가거나 연결이 끊겨 내 플레이어가 없어지면 닫는다.
        _localPlayer.Player.Where(_player => _player == null).Subscribe(_ => Close(false)).AddTo(_disposables);
    }

    /// <summary>로딩 화면 뒤에서 모든 탭을 한 번 그린다. 안 하면 처음 Tab을 누를 때 카드를 한꺼번에 깨우느라 30ms 넘게 끊긴다.</summary>
    public void Warm(Vector3 _point, Vector3 _forward)
    {
        _view.Show();
        _view.SetAllTabsShown(true);
        Refresh();
        Observable.TimerFrame(WARM_FRAMES).Subscribe(_ => EndWarm()).AddTo(_disposables);
    }

    private void EndWarm()
    {
        _view.SetAllTabsShown(false);
        // 그 사이 Tab으로 열었으면 그대로 둔다.
        if (!_isOpen)
        {
            _view.Hide();
        }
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

        // ESC 메뉴가 열려 있으면 무시한다(키 설정에서 새 키로 Tab을 누를 수 있게).
        if (_localPlayer.Player.CurrentValue == null || _cursor.IsMenuOpen.CurrentValue || _cursor.AreWindowsBlocked.CurrentValue)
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

    // 다른 창(숲 지도)이 이어 열린다. 커서 창 상태는 그 창이 OpenWindow로 이어 쓰니 건드리지 않는다.
    private void HideForOtherWindow()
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
        _view.SetForestProgress(_run.TreesFelled.CurrentValue, _settings.TreeGoal);
        int _relicsFound = _relics.Found.CurrentValue;
        int _seeds = _teamMoney.Seeds.CurrentValue;
        _view.SetSeeds(_seeds);
        foreach (UpgradeData _upgrade in _catalog.Upgrades)
        {
            if (_upgrade == null)
            {
                continue;
            }

            // 씨앗 강화는 씨앗 탭에서 씨앗으로 산다. 살 수 있는지는 그 재화로 본다.
            long _balance = _upgrade.Currency == UpgradeCurrency.Seed ? _seeds : _money;
            long _nextCost = _upgrades.GetNextCost(_upgrade);
            bool _affordable = _nextCost >= 0 && _nextCost <= _balance;
            // 한 번 산 카드도 다 살 때까지 돈이 되면 다시 살 수 있게 보인다(전에는 1단계에서 버튼이 꺼졌다).
            UpgradeNodeState _state = UpgradeNodeStateResolver.ForCard(
                UpgradeNodeStateResolver.Resolve(_upgrades, _upgrade, _balance, _relicsFound), _affordable);
            _view.SetNode(_upgrade, _state, _upgrades.GetLevel(_upgrade), _nextCost, _affordable);
        }
    }

    private void RefreshForestProgressIfOpen()
    {
        if (_isOpen)
        {
            _view.SetForestProgress(_run.TreesFelled.CurrentValue, _settings.TreeGoal);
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
