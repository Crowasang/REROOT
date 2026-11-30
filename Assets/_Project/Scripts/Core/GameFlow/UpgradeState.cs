using Cysharp.Threading.Tasks;
using R3;

// 강화 스킬트리 단계. 화면을 열어 노드 상태를 그리고, 클릭을 받아 구매한다.
// 엔딩 강화는 확인 창을 거쳐 사고 바로 엔딩 씬으로 넘어간다. 이미 산 엔딩을 누르면 엔딩을 다시 본다.
public sealed class UpgradeState : IGameState
{
    private readonly IUpgradeService _upgrades;
    private readonly IWallet _wallet;
    private readonly UpgradeCatalog _catalog;
    private readonly IUpgradeTreeView _view;
    private readonly ISceneLoader _sceneLoader;
    private CompositeDisposable _subscriptions;
    private bool _isEnding;

    public UpgradeState(IUpgradeService _upgrades, IWallet _wallet, UpgradeCatalog _catalog, IUpgradeTreeView _view, ISceneLoader _sceneLoader)
    {
        this._upgrades = _upgrades;
        this._wallet = _wallet;
        this._catalog = _catalog;
        this._view = _view;
        this._sceneLoader = _sceneLoader;
    }

    public void Enter(IGameStateMachine _owner)
    {
        _isEnding = false;
        _subscriptions = new CompositeDisposable();
        _view.HideEndingConfirm();
        _view.Show();

        // 나무 수나 레벨이 바뀌면 모든 노드를 다시 그린다(새로 열리는 노드, 비용 색).
        _wallet.Wood.Subscribe(_wood =>
        {
            _view.SetWood(_wood);
            RefreshAll();
        }).AddTo(_subscriptions);
        _upgrades.OnLevelChanged.Subscribe(_ => RefreshAll()).AddTo(_subscriptions);

        _view.OnNodeClicked.Subscribe(HandleNodeClicked).AddTo(_subscriptions);
        _view.OnEndingConfirmed.Subscribe(_ => HandleEndingConfirmed()).AddTo(_subscriptions);
        _view.OnEndingCanceled.Subscribe(_ => _view.HideEndingConfirm()).AddTo(_subscriptions);
        _view.OnStartClicked.Where(_ => !_isEnding).Subscribe(_ => _owner.ChangeState<ForestState>()).AddTo(_subscriptions);
    }

    public void Exit()
    {
        _subscriptions?.Dispose();
        _subscriptions = null;
        _view.HideEndingConfirm();
        _view.Hide();
    }

    private void RefreshAll()
    {
        int _wood = _wallet.Wood.CurrentValue;
        foreach (UpgradeData _upgrade in _catalog.Upgrades)
        {
            if (_upgrade != null)
            {
                _view.SetNode(_upgrade, UpgradeNodeStateResolver.Resolve(_upgrades, _upgrade, _wood), _upgrades.GetLevel(_upgrade), _upgrades.GetNextCost(_upgrade));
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

        if (_upgrades.TryPurchase(_upgrade))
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
