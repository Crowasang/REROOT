using System;
using System.Collections.Generic;
using R3;
using Unity.Netcode;
using VContainer;

// 협동 팀 강화(씬 NetworkBehaviour). 호스트가 팀 지갑으로 강화를 사고, 카탈로그 순서의 레벨 목록을 NetworkList로 모두에게 나눈다.
// 참가자는 구매 요청만 보내고, 받은 레벨을 자기 컴퓨터의 협동 UpgradeService에 맞춰 강화창이 같은 레벨을 그린다.
// 스탯 계산(대미지·가방 용량·분쇄 속도 등)은 서버만 하므로 참가자의 레벨은 화면용이다.
// 호스트가 방을 열면 호스트 세이브(ICoopWorldStore)의 팀 지갑과 강화로 이어서 한다(세이브가 없으면 0부터).
public class TeamUpgradeSync : NetworkBehaviour, ITeamUpgrades
{
    private readonly Subject<UpgradePurchaseResult> _onPurchaseResult = new();
    private readonly List<int> _levelBuffer = new();
    private NetworkList<int> _levels;

    private UpgradeCatalog _catalog;
    // Load(SaveData)로 레벨·돈을 한 번에 맞추려고 구체 타입을 받는다(협동 씬에만 있는 인스턴스, 저장은 CoopWorldSaver가 모아서 한다).
    private UpgradeService _upgrades;
    private Wallet _wallet;
    private ICoopWorldStore _worldStore;
    private IDisposable _levelSubscription;

    public Observable<UpgradePurchaseResult> OnPurchaseResult => _onPurchaseResult;

    private void Awake()
    {
        _levels = new NetworkList<int>();
    }

    [Inject]
    public void Construct(UpgradeCatalog _catalog, UpgradeService _upgrades, Wallet _wallet, ICoopWorldStore _worldStore)
    {
        this._catalog = _catalog;
        this._upgrades = _upgrades;
        this._wallet = _wallet;
        this._worldStore = _worldStore;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            SaveData _team = _worldStore.Snapshot.ToSaveData();
            _wallet.Load(_team);
            _upgrades.Load(_team);

            _levels.Clear();
            foreach (int _level in TeamUpgradeLevels.Capture(_catalog, _upgrades))
            {
                _levels.Add(_level);
            }

            _levelSubscription?.Dispose();
            _levelSubscription = _upgrades.OnLevelChanged.Subscribe(WriteLevel);
            return;
        }

        _levels.OnListChanged += HandleLevelsChanged;
        ApplyLevels();
    }

    public override void OnNetworkDespawn()
    {
        _levelSubscription?.Dispose();
        _levelSubscription = null;

        if (!IsServer)
        {
            _levels.OnListChanged -= HandleLevelsChanged;
            // 나간 참가자의 강화창이 지난 세계의 레벨을 들고 있지 않게 비운다.
            _upgrades.Load(new SaveData());
        }
    }

    public override void OnDestroy()
    {
        _levelSubscription?.Dispose();
        _onPurchaseResult.Dispose();
        base.OnDestroy();
    }

    public void RequestPurchase(UpgradeData _upgrade)
    {
        int _index = TeamUpgradeLevels.IndexOf(_catalog, _upgrade);
        if (!IsSpawned || _index < 0)
        {
            return;
        }

        PurchaseServerRpc(_index, _upgrades.GetLevel(_upgrade));
    }

    private void WriteLevel(UpgradeData _upgrade)
    {
        int _index = TeamUpgradeLevels.IndexOf(_catalog, _upgrade);
        if (_index < 0 || _index >= _levels.Count)
        {
            return;
        }

        int _level = _upgrades.GetLevel(_upgrade);
        if (_levels[_index] != _level)
        {
            _levels[_index] = _level;
        }
    }

    private void HandleLevelsChanged(NetworkListEvent<int> _event)
    {
        ApplyLevels();
    }

    private void ApplyLevels()
    {
        _levelBuffer.Clear();
        foreach (int _level in _levels)
        {
            _levelBuffer.Add(_level);
        }

        _upgrades.Load(TeamUpgradeLevels.ToSaveData(_catalog, _levelBuffer));
    }

    // 서버에서 실행된다. 번호가 틀리거나(조작된 요청) 그사이 다른 사람이 같은 칸을 샀으면 거절로 답한다.
    [Rpc(SendTo.Server)]
    private void PurchaseServerRpc(int _index, int _seenLevel, RpcParams _rpcParams = default)
    {
        UpgradeData _upgrade = TeamUpgradeLevels.At(_catalog, _index);
        bool _isSuccess = TeamUpgradeLevels.TryPurchaseSeen(_upgrades, _upgrade, _seenLevel);
        PurchaseResultClientRpc(_index, _isSuccess, RpcTarget.Single(_rpcParams.Receive.SenderClientId, RpcTargetUse.Temp));
    }

    // 요청한 사람만 받는다.
    [Rpc(SendTo.SpecifiedInParams)]
    private void PurchaseResultClientRpc(int _index, bool _isSuccess, RpcParams _rpcParams)
    {
        UpgradeData _upgrade = TeamUpgradeLevels.At(_catalog, _index);
        if (_upgrade != null)
        {
            _onPurchaseResult.OnNext(new UpgradePurchaseResult(_upgrade, _isSuccess));
        }
    }
}
