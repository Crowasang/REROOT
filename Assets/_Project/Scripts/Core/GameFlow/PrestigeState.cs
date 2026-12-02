using R3;

// 환생 스킬창 단계. 환생한 직후(UpgradeState에서 REROOT 확인) 열린다.
// 세계수의 씨앗으로 영구 강화(씨앗 강화)를 사고, Continue를 누르면 초기화된 일반 강화 화면(UpgradeState)으로 돌아간다.
// Continue 때 Head Start(StartingWood)만큼 목재를 준다.
public sealed class PrestigeState : IGameState
{
    private readonly IUpgradeService _upgrades;
    private readonly IWallet _wallet;
    private readonly UpgradeCatalog _catalog;
    private readonly IPrestigeView _view;
    private readonly IPrestigeService _prestige;
    private readonly IStatService _stats;
    private CompositeDisposable _subscriptions;

    public PrestigeState(IUpgradeService _upgrades, IWallet _wallet, UpgradeCatalog _catalog, IPrestigeView _view, IPrestigeService _prestige, IStatService _stats)
    {
        this._upgrades = _upgrades;
        this._wallet = _wallet;
        this._catalog = _catalog;
        this._view = _view;
        this._prestige = _prestige;
        this._stats = _stats;
    }

    public void Enter(IGameStateMachine _owner)
    {
        _subscriptions = new CompositeDisposable();
        _view.Show();
        _view.SetPrestigeCount(_prestige.PrestigeCount.CurrentValue, _prestige.MaxPrestiges);

        // 씨앗이나 레벨이 바뀌면 영구 강화 노드를 다시 그린다.
        _wallet.Seeds.Subscribe(_seeds =>
        {
            _view.SetSeeds(_seeds);
            RefreshAll();
        }).AddTo(_subscriptions);
        _upgrades.OnLevelChanged.Subscribe(_ => RefreshAll()).AddTo(_subscriptions);

        _view.OnNodeClicked.Subscribe(HandleNodeClicked).AddTo(_subscriptions);
        _view.OnContinueClicked.Subscribe(_ => Continue(_owner)).AddTo(_subscriptions);
    }

    public void Exit()
    {
        _subscriptions?.Dispose();
        _subscriptions = null;
        _view.Hide();
    }

    private void RefreshAll()
    {
        int _seeds = _wallet.Seeds.CurrentValue;
        foreach (UpgradeData _upgrade in _catalog.Upgrades)
        {
            if (_upgrade != null && _upgrade.Currency == UpgradeCurrency.Seed)
            {
                _view.SetNode(_upgrade, UpgradeNodeStateResolver.Resolve(_upgrades, _upgrade, _seeds, _prestige.PrestigeCount.CurrentValue), _upgrades.GetLevel(_upgrade), _upgrades.GetNextCost(_upgrade));
            }
        }
    }

    // Head Start: 이 창은 환생 직후에만 열리므로, 나갈 때 한 번 시작 목재를 준다(이 창에서 방금 산 것도 들어간다).
    private void Continue(IGameStateMachine _owner)
    {
        int _startingWood = UnityEngine.Mathf.RoundToInt(_stats.Evaluate(StatType.StartingWood, 0f));
        if (_startingWood > 0)
        {
            _wallet.AddWood(_startingWood);
        }

        _owner.ChangeState<UpgradeState>();
    }

    private void HandleNodeClicked(UpgradeData _upgrade)
    {
        if (_upgrade.Currency == UpgradeCurrency.Seed && _upgrades.TryPurchase(_upgrade))
        {
            _view.PlayPurchased(_upgrade);
        }
        else
        {
            _view.PlayRejected(_upgrade);
        }
    }
}
