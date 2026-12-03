using Cysharp.Threading.Tasks;
using R3;

// 강화 스킬트리 단계. 화면을 열어 노드 상태를 그리고, 클릭을 받아 구매한다. 다음 세션에 들어갈 스테이지도 여기서 고른다.
// 엔딩 강화는 확인 창을 거쳐 사고 바로 엔딩 씬으로 넘어간다. 이미 산 엔딩을 누르면 엔딩을 다시 본다.
public sealed class UpgradeState : IGameState
{
    private readonly IUpgradeService _upgrades;
    private readonly IWallet _wallet;
    private readonly UpgradeCatalog _catalog;
    private readonly IUpgradeTreeView _view;
    private readonly ISceneLoader _sceneLoader;
    private readonly IStageService _stages;
    private readonly IPrestigeService _prestige;
    private readonly System.Collections.Generic.List<StageListItem> _stageListItems = new();
    private CompositeDisposable _subscriptions;
    private bool _isEnding;

    public UpgradeState(IUpgradeService _upgrades, IWallet _wallet, UpgradeCatalog _catalog, IUpgradeTreeView _view, ISceneLoader _sceneLoader, IStageService _stages, IPrestigeService _prestige)
    {
        this._upgrades = _upgrades;
        this._wallet = _wallet;
        this._catalog = _catalog;
        this._view = _view;
        this._sceneLoader = _sceneLoader;
        this._stages = _stages;
        this._prestige = _prestige;
    }

    public void Enter(IGameStateMachine _owner)
    {
        _isEnding = false;
        _subscriptions = new CompositeDisposable();
        _view.HideEndingConfirm();
        _view.HidePrestigeConfirm();
        _view.Show();

        // 나무 수나 레벨이 바뀌면 모든 노드를 다시 그린다(새로 열리는 노드, 비용 색).
        _wallet.Wood.Subscribe(_wood =>
        {
            _view.SetWood(_wood);
            RefreshAll();
        }).AddTo(_subscriptions);

        // REROOT(환생): 이번 회차에 번 목재가 바뀌면 진행 바를 다시 그린다. 확인 창을 거쳐 환생하고 환생 스킬창으로 간다.
        _prestige.RunWoodEarned.Subscribe(_ => RefreshPrestige()).AddTo(_subscriptions);
        // 환생 횟수가 바뀌면 환생이 필요한 노드(4·6·8스테이지 해금)가 열릴 수 있다.
        _prestige.PrestigeCount.Skip(1).Subscribe(_ => RefreshAll()).AddTo(_subscriptions);
        _view.OnPrestigeClicked.Where(_ => !_isEnding && _prestige.CanPrestige).Subscribe(_ => _view.ShowPrestigeConfirm()).AddTo(_subscriptions);
        _view.OnPrestigeCanceled.Subscribe(_ => _view.HidePrestigeConfirm()).AddTo(_subscriptions);
        _view.OnPrestigeConfirmed.Where(_ => !_isEnding).Subscribe(_ =>
        {
            _view.HidePrestigeConfirm();
            if (_prestige.TryPrestige())
            {
                _owner.ChangeState<PrestigeState>();
            }
        }).AddTo(_subscriptions);
        // 레벨이 바뀌면 스테이지 화살표와 REROOT 버튼도 다시 그린다
        // (열린 스테이지 수가 바뀌고, 환생 조건인 스테이지 해금을 샀을 수 있다).
        _upgrades.OnLevelChanged.Subscribe(_ =>
        {
            RefreshAll();
            RefreshStage();
            RefreshPrestige();
        }).AddTo(_subscriptions);

        _view.OnNodeClicked.Subscribe(HandleNodeClicked).AddTo(_subscriptions);
        _view.OnEndingConfirmed.Subscribe(_ => HandleEndingConfirmed()).AddTo(_subscriptions);
        _view.OnEndingCanceled.Subscribe(_ => _view.HideEndingConfirm()).AddTo(_subscriptions);
        _view.OnStartClicked.Where(_ => !_isEnding).Subscribe(_ => _owner.ChangeState<ForestState>()).AddTo(_subscriptions);

        // 스테이지 선택기: 고른 스테이지가 바뀌면(화살표, 새 스테이지 해금) 다시 그린다.
        _stages.Selected.Subscribe(_ => RefreshStage()).AddTo(_subscriptions);
        _view.OnPreviousStageClicked.Where(_ => !_isEnding).Subscribe(_ => _stages.SelectPrevious()).AddTo(_subscriptions);
        _view.OnNextStageClicked.Where(_ => !_isEnding).Subscribe(_ => _stages.SelectNext()).AddTo(_subscriptions);

        // 스테이지 목록 창: 이름을 누르면 모든 스테이지를 보여주고, 열린 스테이지를 누르면 고르고 닫는다.
        _view.OnStageNameClicked.Where(_ => !_isEnding).Subscribe(_ => ShowStageList()).AddTo(_subscriptions);
        _view.OnStageListPicked.Subscribe(HandleStagePicked).AddTo(_subscriptions);
        _view.OnStageListClosed.Subscribe(_ => _view.HideStageList()).AddTo(_subscriptions);
    }

    private void ShowStageList()
    {
        _stageListItems.Clear();
        int _prestigeCount = _prestige.PrestigeCount.CurrentValue;
        foreach (StageData _stage in _stages.Stages)
        {
            if (_stage == null)
            {
                continue;
            }

            bool _isUnlocked = _stages.IsUnlocked(_stage);
            int _requiredPrestiges = !_isUnlocked && _stage.UnlockUpgrade != null && _stage.UnlockUpgrade.RequiredPrestiges > _prestigeCount
                ? _stage.UnlockUpgrade.RequiredPrestiges
                : 0;
            _stageListItems.Add(new StageListItem(_stage.StageNumber, _stage.StageName, _isUnlocked, _stage == _stages.Selected.CurrentValue, _requiredPrestiges));
        }

        _view.ShowStageList(_stageListItems);
    }

    // index는 목록 창에 보여준 순서(= 카탈로그에서 null을 뺀 순서).
    private void HandleStagePicked(int _index)
    {
        int _visible = 0;
        foreach (StageData _stage in _stages.Stages)
        {
            if (_stage == null)
            {
                continue;
            }

            if (_visible++ != _index)
            {
                continue;
            }

            if (_stages.IsUnlocked(_stage))
            {
                _stages.Select(_stage);
                _view.HideStageList();
            }

            return;
        }
    }

    private void RefreshPrestige()
    {
        string _requiredStage = _prestige.IsStageReached ? null : _prestige.RequiredStageName;
        _view.SetPrestige(_prestige.RunWoodEarned.CurrentValue, _prestige.RequiredWood, _prestige.CanPrestige, _prestige.IsMaxed, _requiredStage);
    }

    private void RefreshStage()
    {
        StageData _stage = _stages.Selected.CurrentValue;
        _view.SetStage(_stage != null ? _stage.StageName : string.Empty, _stages.HasPrevious, _stages.HasNext);
    }

    public void Exit()
    {
        _subscriptions?.Dispose();
        _subscriptions = null;
        _view.HideEndingConfirm();
        _view.HidePrestigeConfirm();
        _view.HideStageList();
        _view.Hide();
    }

    private void RefreshAll()
    {
        int _wood = _wallet.Wood.CurrentValue;
        foreach (UpgradeData _upgrade in _catalog.Upgrades)
        {
            // 씨앗 영구 강화는 환생 스킬창(PrestigeState)이 그린다.
            if (_upgrade != null && _upgrade.Currency == UpgradeCurrency.Wood)
            {
                bool _previousOpen = StageUnlockOrder.IsPreviousStageOpen(_upgrades, _stages.Stages, _upgrade);
                UpgradeNodeState _state = UpgradeNodeStateResolver.Resolve(_upgrades, _upgrade, _wood, _prestige.PrestigeCount.CurrentValue, _previousOpen);
                string _requiredStage = _state == UpgradeNodeState.NeedsPreviousStage ? StageUnlockOrder.PreviousStage(_stages.Stages, _upgrade).StageName : null;
                _view.SetNode(_upgrade, _state, _upgrades.GetLevel(_upgrade), _upgrades.GetNextCost(_upgrade), _requiredStage);
            }
        }
    }

    private void HandleNodeClicked(UpgradeData _upgrade)
    {
        if (_isEnding)
        {
            return;
        }

        if (IsEnding(_upgrade))
        {
            if (_upgrades.IsMaxLevel(_upgrade))
            {
                StartEnding();
            }
            else if (_upgrades.CanPurchase(_upgrade))
            {
                _view.ShowEndingConfirm();
            }
            else
            {
                _view.PlayRejected(_upgrade);
            }

            return;
        }

        // 환생 횟수·스테이지 순서 조건은 강화 서비스(Root)가 환생·스테이지를 모르므로 여기서 막는다.
        if (UpgradeNodeStateResolver.IsPrestigeEnough(_upgrade, _prestige.PrestigeCount.CurrentValue)
            && StageUnlockOrder.IsPreviousStageOpen(_upgrades, _stages.Stages, _upgrade)
            && _upgrades.TryPurchase(_upgrade))
        {
            _view.PlayPurchased(_upgrade);
        }
        else
        {
            _view.PlayRejected(_upgrade);
        }
    }

    private void HandleEndingConfirmed()
    {
        if (_isEnding)
        {
            return;
        }

        _view.HideEndingConfirm();
        UpgradeData _ending = _catalog.EndingUpgrade;
        if (_upgrades.TryPurchase(_ending))
        {
            _view.PlayPurchased(_ending);
            StartEnding();
        }
        else
        {
            _view.PlayRejected(_ending);
        }
    }

    // 씬 전환은 한 번만. 저장은 SceneLoader가 넘어가기 전에 한다.
    private void StartEnding()
    {
        _isEnding = true;
        _sceneLoader.LoadAsync(SceneId.Ending).Forget();
    }

    private bool IsEnding(UpgradeData _upgrade)
    {
        return _catalog.EndingUpgrade != null && _upgrade == _catalog.EndingUpgrade;
    }
}
