using System;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 협동 판 흐름(씬 NetworkBehaviour). 규칙은 CoopRunLedger(순수)가 정하고, 서버가 그 값을 NetworkVariable로 모두에게 나눈다.
// REROOT(호스트만): 돈을 내고 씨앗을 받은 뒤 판을 초기화한다(돈 강화·돈·바닥 목재·가방·분쇄기·숲). 씨앗·씨앗 강화·환생 횟수는 남는다.
// 다음 판 시작(호스트만): Head Start 돈을 주고 모두 시작 자리로 돌려보낸다.
// 참가자가 보낸 요청은 보낸 사람이 호스트가 아니면 버린다.
public class CoopRunSync : NetworkBehaviour, ICoopRun
{
    private readonly NetworkVariable<CoopRunState> _state = new();
    private readonly NetworkVariable<int> _prestigeCount = new();
    private readonly NetworkVariable<int> _treesFelled = new();
    private readonly NetworkVariable<int> _lastSeedsGained = new();
    private readonly ReactiveProperty<CoopRunState> _stateView = new(CoopRunState.Playing);
    private readonly ReactiveProperty<int> _prestigeView = new(0);
    private readonly ReactiveProperty<int> _treesFelledView = new(0);
    private readonly ReactiveProperty<int> _rerootCostView = new(0);
    private readonly ReactiveProperty<int> _seedsPreviewView = new(0);
    private readonly ReactiveProperty<int> _lastSeedsView = new(0);

    private RerootSettings _settings;
    private CoopSettings _coopSettings;
    private NetworkForest _networkForest;
    private IWallet _wallet;
    private IUpgradeService _upgrades;
    private IStatService _stats;
    private IWoodChunkSpawner _chunkSpawner;
    private IGrindZone _grindZone;
    private IConnectionService _connection;
    private ICoopWorldStore _worldStore;
    private CoopRunLedger _ledger;
    private IDisposable _felledSubscription;

    public ReadOnlyReactiveProperty<CoopRunState> State => _stateView;
    public ReadOnlyReactiveProperty<int> PrestigeCount => _prestigeView;
    public ReadOnlyReactiveProperty<int> TreesFelled => _treesFelledView;
    public ReadOnlyReactiveProperty<int> RerootCost => _rerootCostView;
    public ReadOnlyReactiveProperty<int> SeedsPreview => _seedsPreviewView;
    public ReadOnlyReactiveProperty<int> LastSeedsGained => _lastSeedsView;
    // NetworkBehaviour.IsHost와 이름이 겹치므로 인터페이스로만 드러낸다(프레젠터는 ICoopRun으로 읽는다).
    bool ICoopRun.IsHost => _connection != null && _connection.IsHost;

    [Inject]
    public void Construct(
        RerootSettings _settings,
        NetworkForest _networkForest,
        IWallet _wallet,
        IUpgradeService _upgrades,
        IStatService _stats,
        IWoodChunkSpawner _chunkSpawner,
        IGrindZone _grindZone,
        IConnectionService _connection,
        ICoopWorldStore _worldStore,
        CoopSettings _coopSettings)
    {
        this._settings = _settings;
        this._networkForest = _networkForest;
        this._wallet = _wallet;
        this._upgrades = _upgrades;
        this._stats = _stats;
        this._chunkSpawner = _chunkSpawner;
        this._grindZone = _grindZone;
        this._connection = _connection;
        this._worldStore = _worldStore;
        this._coopSettings = _coopSettings;
        _ledger = CreateLedger();
        RefreshViews();
    }

    public override void OnNetworkSpawn()
    {
        _state.OnValueChanged += HandleStateChanged;
        _prestigeCount.OnValueChanged += HandleIntChanged;
        _treesFelled.OnValueChanged += HandleIntChanged;
        _lastSeedsGained.OnValueChanged += HandleIntChanged;

        if (IsServer)
        {
            // 호스트 세이브에서 판 기록(환생 횟수·이번 판 나무 수·REROOT 화면 중인지)을 이어받는다. 세이브가 없으면 처음부터.
            // 저장된 숲을 이어 깔 수 없으면(NetworkForest가 새 숲을 깐다) 벤 수도 0부터.
            _ledger = CreateLedger();
            CoopWorldData _world = _worldStore.Snapshot;
            _ledger.Restore(_world.IsRerooting ? CoopRunState.Rerooting : CoopRunState.Playing, _world.PrestigeCount, _world.RestoredTreesFelled(_coopSettings.ForestLayoutVersion));
            _lastSeedsGained.Value = 0;
            WriteLedger();
            _felledSubscription?.Dispose();
            _felledSubscription = _networkForest.OnTreeFelledOnServer.Subscribe(_ => HandleTreeFelled());
        }

        SyncFromNetwork();
    }

    public override void OnNetworkDespawn()
    {
        _state.OnValueChanged -= HandleStateChanged;
        _prestigeCount.OnValueChanged -= HandleIntChanged;
        _treesFelled.OnValueChanged -= HandleIntChanged;
        _lastSeedsGained.OnValueChanged -= HandleIntChanged;
        _felledSubscription?.Dispose();
        _felledSubscription = null;

        // 나간 뒤 로비 화면에 지난 판의 REROOT 화면이 남지 않게 처음 값으로 돌린다.
        _ledger = CreateLedger();
        _lastSeedsView.Value = 0;
        RefreshViews();
    }

    public override void OnDestroy()
    {
        _felledSubscription?.Dispose();
        _stateView.Dispose();
        _prestigeView.Dispose();
        _treesFelledView.Dispose();
        _rerootCostView.Dispose();
        _seedsPreviewView.Dispose();
        _lastSeedsView.Dispose();
        base.OnDestroy();
    }

    public void RequestReroot()
    {
        if (IsSpawned)
        {
            RerootServerRpc();
        }
    }

    public void RequestStartRun()
    {
        if (IsSpawned)
        {
            StartRunServerRpc();
        }
    }

    [Rpc(SendTo.Server)]
    private void RerootServerRpc(RpcParams _rpcParams = default)
    {
        if (_rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId)
        {
            return;
        }

        if (!_ledger.TryReroot(_wallet.Wood.CurrentValue, out int _cost, out int _seeds))
        {
            return;
        }

        _wallet.TrySpendWood(_cost);
        _wallet.AddSeeds(_seeds);
        _lastSeedsGained.Value = _seeds;
        ResetRun();
        WriteLedger();
    }

    [Rpc(SendTo.Server)]
    private void StartRunServerRpc(RpcParams _rpcParams = default)
    {
        if (_rpcParams.Receive.SenderClientId != NetworkManager.ServerClientId || !_ledger.TryStart())
        {
            return;
        }

        int _startingMoney = Mathf.Max(0, Mathf.RoundToInt(_stats.Evaluate(StatType.StartingWood, 0f)));
        if (_startingMoney > 0)
        {
            _wallet.AddWood(_startingMoney);
        }

        foreach (NetworkClient _client in NetworkManager.ConnectedClientsList)
        {
            CoopPlayer _player = FindPlayer(_client);
            if (_player != null)
            {
                _player.ReturnToSpawnRpc();
            }
        }

        WriteLedger();
    }

    // 서버 전용. 이번 판 것만 지운다(씨앗·씨앗 강화·환생 횟수는 남는다).
    private void ResetRun()
    {
        _upgrades.ResetRunUpgrades();
        _wallet.ClearWood();
        _chunkSpawner.ServerClearAll();
        foreach (NetworkClient _client in NetworkManager.ConnectedClientsList)
        {
            CoopPlayer _player = FindPlayer(_client);
            if (_player != null)
            {
                _player.Backpack.ServerTakeAll();
            }
        }

        _grindZone.ServerClear();
        _networkForest.ServerRespawn();
    }

    private static CoopPlayer FindPlayer(NetworkClient _client)
    {
        if (_client == null || _client.PlayerObject == null)
        {
            return null;
        }

        return _client.PlayerObject.GetComponent<CoopPlayer>();
    }

    private void HandleTreeFelled()
    {
        _ledger.CountFelled();
        _treesFelled.Value = _ledger.TreesFelled;
    }

    private CoopRunLedger CreateLedger()
    {
        return new CoopRunLedger(_settings.BaseCost, _settings.CostGrowth, _settings.TreesPerSeed);
    }

    // 서버 전용. 규칙 상태를 모두에게 보낸다.
    private void WriteLedger()
    {
        _state.Value = _ledger.State;
        _prestigeCount.Value = _ledger.PrestigeCount;
        _treesFelled.Value = _ledger.TreesFelled;
    }

    private void HandleStateChanged(CoopRunState _previous, CoopRunState _current)
    {
        SyncFromNetwork();
    }

    private void HandleIntChanged(int _previous, int _current)
    {
        SyncFromNetwork();
    }

    // 참가자는 받은 값으로 규칙을 맞춰 비용·씨앗 미리보기를 같은 식으로 계산한다. 서버는 규칙이 원본이다.
    private void SyncFromNetwork()
    {
        if (!IsServer)
        {
            _ledger.Restore(_state.Value, _prestigeCount.Value, _treesFelled.Value);
        }

        _lastSeedsView.Value = _lastSeedsGained.Value;
        RefreshViews();
    }

    private void RefreshViews()
    {
        _prestigeView.Value = _ledger.PrestigeCount;
        _treesFelledView.Value = _ledger.TreesFelled;
        _rerootCostView.Value = _ledger.RerootCost;
        _seedsPreviewView.Value = _ledger.SeedsPreview;
        // 상태는 마지막에 바꿔, 화면이 열릴 때 비용·씨앗 값이 이미 새 값이게 한다.
        _stateView.Value = _ledger.State;
    }
}
