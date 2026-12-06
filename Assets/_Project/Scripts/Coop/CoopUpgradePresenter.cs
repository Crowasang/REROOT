using System;
using R3;
using VContainer.Unity;

// 협동 강화창(Tab)과 팀 강화를 잇는다. 어디서든 Tab으로 열고 닫으며, 열려 있어도 게임은 멈추지 않는다(멀티).
// 열면 커서를 풀고, 닫기 버튼·Tab으로 닫으면 다시 잠근다. ESC로 닫으면 커서는 풀린 채로 둔다(ESC는 원래 커서를 푸는 키).
// 노드 상태는 팀 돈(ITeamMoney)과 이 컴퓨터의 협동 강화 레벨(IUpgradeService, 호스트 값으로 맞춰짐)로 그린다.
public sealed class CoopUpgradePresenter : IStartable, IDisposable
{
    private readonly ICoopUpgradeView _view;
    private readonly IUpgradeService _upgrades;
    private readonly UpgradeCatalog _catalog;
    private readonly ITeamMoney _teamMoney;
    private readonly ITeamUpgrades _teamUpgrades;
    private readonly ILocalPlayer _localPlayer;
    private readonly ICoopCursor _cursor;
    private readonly CompositeDisposable _disposables = new();
    private bool _isOpen;

    public CoopUpgradePresenter(ICoopUpgradeView _view, IUpgradeService _upgrades, UpgradeCatalog _catalog, ITeamMoney _teamMoney,
        ITeamUpgrades _teamUpgrades, ILocalPlayer _localPlayer, ICoopCursor _cursor)
    {
        this._view = _view;
        this._upgrades = _upgrades;
        this._catalog = _catalog;
        this._teamMoney = _teamMoney;
        this._teamUpgrades = _teamUpgrades;
        this._localPlayer = _localPlayer;
        this._cursor = _cursor;
    }

    public void Start()
    {
        _view.Hide();

        _view.OnToggleRequested.Subscribe(_ => Toggle()).AddTo(_disposables);
        _view.OnCloseRequested.Subscribe(_ => Close(true)).AddTo(_disposables);
        _view.OnCancelRequested.Subscribe(_ => Close(false)).AddTo(_disposables);
        _view.OnNodeClicked.Subscribe(_teamUpgrades.RequestPurchase).AddTo(_disposables);

        _teamUpgrades.OnPurchaseResult.Subscribe(HandlePurchaseResult).AddTo(_disposables);
        _upgrades.OnLevelChanged.Subscribe(_ => RefreshIfOpen()).AddTo(_disposables);
        _teamMoney.Money.Subscribe(_ => RefreshIfOpen()).AddTo(_disposables);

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

        if (_localPlayer.Player.CurrentValue == null)
        {
            return;
        }

        // 창을 먼저 켜야 노드가 깨어난 뒤(레벨 점 생성) 상태를 받는다.
        _isOpen = true;
        _view.Show();
        Refresh();
        _cursor.Unlock();
    }

    private void Close(bool _relockCursor)
    {
        if (!_isOpen)
        {
            return;
        }

        _isOpen = false;
        _view.Hide();
        if (_relockCursor)
        {
            _cursor.Lock();
        }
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
        int _money = _teamMoney.Money.CurrentValue;
        _view.SetMoney(_money);
        foreach (UpgradeData _upgrade in _catalog.Upgrades)
        {
            if (_upgrade == null)
            {
                continue;
            }

            // 협동 강화에는 환생 조건이 없다(팀 환생은 다음 계획). 환생 횟수는 0으로 본다.
            UpgradeNodeState _state = UpgradeNodeStateResolver.Resolve(_upgrades, _upgrade, _money, 0);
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
