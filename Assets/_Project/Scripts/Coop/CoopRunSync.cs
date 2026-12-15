using System;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 협동 판 흐름(씬 NetworkBehaviour). 규칙은 CoopRunLedger(순수)가 정하고, 서버가 그 값을 NetworkVariable로 모두에게 나눈다.
// REROOT(호스트만): 돈을 내고 씨앗을 받은 뒤 판을 초기화한다(돈 강화·돈·바닥 목재·가방·분쇄기·숲). 씨앗·씨앗 강화·환생 횟수는 남는다.
// 환생 스킬(씨앗 강화)을 모두 사면 마지막 숲이 되어 REROOT가 막힌다.
// 다음 판 시작(호스트만): 출발 자금(Starting Funds) 돈을 주고 모두 시작 자리로 돌려보낸다.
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
    private readonly ReactiveProperty<long> _rerootCostView = new(0);
    private readonly ReactiveProperty<int> _seedsPreviewView = new(0);
    private readonly ReactiveProperty<int> _lastSeedsView = new(0);
    private readonly ReactiveProperty<bool> _finalForestView = new(false);
    private readonly NetworkVariable<double> _endingPlaySeconds = new();
    private readonly ReactiveProperty<double> _endingPlaySecondsView = new(0d);
    // 심기 연출: 심는 사람(마지막에 세계수를 친 사람)과 시작 서버 시각(초). 모든 컴퓨터가 이 시각 기준으로 같은 장면을 재생한다.
    private readonly NetworkVariable<ulong> _planterClientId = new();
    private readonly NetworkVariable<double> _plantStartTime = new();
    private readonly ReactiveProperty<ulong> _planterView = new(0);
    private readonly ReactiveProperty<double> _plantStartView = new(0d);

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
    private IDisposable _levelSubscription;
    private UpgradeCatalog _catalog;
    private IForest _forest;
    private ICrewRoster _crew;
    private PlayClock _clock;

    public ReadOnlyReactiveProperty<CoopRunState> State => _stateView;
    public ReadOnlyReactiveProperty<int> PrestigeCount => _prestigeView;
    public ReadOnlyReactiveProperty<int> TreesFelled => _treesFelledView;
    public ReadOnlyReactiveProperty<long> RerootCost => _rerootCostView;
    public ReadOnlyReactiveProperty<int> SeedsPreview => _seedsPreviewView;
    public ReadOnlyReactiveProperty<int> LastSeedsGained => _lastSeedsView;
    public ReadOnlyReactiveProperty<bool> IsFinalForest => _finalForestView;
    public ReadOnlyReactiveProperty<double> EndingPlaySeconds => _endingPlaySecondsView;
    public ReadOnlyReactiveProperty<ulong> PlanterClientId => _planterView;
    public ReadOnlyReactiveProperty<double> PlantStartTime => _plantStartView;
    public double CurrentPlaySeconds => _clock != null ? _clock.Total(Time.realtimeSinceStartupAsDouble) : _endingPlaySecondsView.Value;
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
        CoopSettings _coopSettings,
        UpgradeCatalog _catalog,
        IForest _forest,
        ICrewRoster _crew)
    {
        this._crew = _crew;
        this._catalog = _catalog;
        this._forest = _forest;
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
        _endingPlaySeconds.OnValueChanged += HandleDoubleChanged;
        _planterClientId.OnValueChanged += HandlePlanterChanged;
        _plantStartTime.OnValueChanged += HandleDoubleChanged;
        // 씨앗 강화 단계는 모든 컴퓨터에 나눠지므로 마지막 숲 여부는 각자 계산한다(REROOT를 막는 건 서버 값).
        _levelSubscription?.Dispose();
        _levelSubscription = _upgrades.OnLevelChanged.Subscribe(_ => UpdateFinalForest());

        if (IsServer)
        {
            // 호스트 세이브에서 판 기록(환생 횟수·이번 판 나무 수·REROOT 화면 중인지)을 이어받는다. 세이브가 없으면 처음부터.
            // 저장된 숲을 이어 깔 수 없으면(NetworkForest가 새 숲을 깐다) 벤 수도 0부터.
            _ledger = CreateLedger();
            CoopWorldData _world = _worldStore.Snapshot;
            _ledger.Restore(RestoredState(_world), _world.PrestigeCount, _world.RestoredTreesFelled(_coopSettings.ForestLayoutVersion));
            _lastSeedsGained.Value = 0;
            // 플레이 시간은 호스트가 방을 연 동안 센다(REROOT 화면 포함).
            _clock = new PlayClock(_world.PlaySeconds, Time.realtimeSinceStartupAsDouble);
            _endingPlaySeconds.Value = _world.HasSeenEnding ? _world.PlaySeconds : 0d;
            WriteLedger();
            _felledSubscription?.Dispose();
            _felledSubscription = _networkForest.OnTreeFelledOnServer.Subscribe(_ => HandleTreeFelled());
        }

        UpdateFinalForest();
        SyncFromNetwork();
    }

    public override void OnNetworkDespawn()
    {
        _state.OnValueChanged -= HandleStateChanged;
        _prestigeCount.OnValueChanged -= HandleIntChanged;
        _treesFelled.OnValueChanged -= HandleIntChanged;
        _lastSeedsGained.OnValueChanged -= HandleIntChanged;
        _endingPlaySeconds.OnValueChanged -= HandleDoubleChanged;
        _planterClientId.OnValueChanged -= HandlePlanterChanged;
        _plantStartTime.OnValueChanged -= HandleDoubleChanged;
        _clock = null;
        _endingPlaySecondsView.Value = 0d;
        _felledSubscription?.Dispose();
        _felledSubscription = null;
        _levelSubscription?.Dispose();
        _levelSubscription = null;

        // 나간 뒤 로비 화면에 지난 판의 REROOT 화면이 남지 않게 처음 값으로 돌린다.
        _ledger = CreateLedger();
        _lastSeedsView.Value = 0;
        _finalForestView.Value = false;
        RefreshViews();
    }

    public override void OnDestroy()
    {
        _felledSubscription?.Dispose();
        _levelSubscription?.Dispose();
        _finalForestView.Dispose();
        _endingPlaySecondsView.Dispose();
        _planterView.Dispose();
        _plantStartView.Dispose();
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

        if (!_ledger.TryReroot(_wallet.Wood.CurrentValue, out long _cost, out int _seeds))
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

        _crew.ServerClearAll();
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
        // 숲 나무를 마지막 한 그루까지 베면 "다 벴음": 안개가 걷히고 세계수를 기다린다.
        if (_forest != null && _ledger.TryClear(_forest.FelledCount, _coopSettings.ForestTreeCount))
        {
            WriteLedger();
        }
    }

    /// <summary>서버 전용. 세계수가 쓰러지면 씨앗 심기 연출. 심는 사람·시작 시각을 먼저 넣어야 연출이 시작될 때 값이 있다.</summary>
    public void ServerPlant(ulong _planter)
    {
        if (!IsServer || !_ledger.TryPlant())
        {
            return;
        }

        _planterClientId.Value = _planter;
        _plantStartTime.Value = NetworkManager.ServerTime.Time;
        WriteLedger();
    }

    /// <summary>서버 전용. 크레딧이 시작될 때 한 번: 걸린 시간을 멈춰 둔다. 이 값이 0보다 크면 세이브에 "엔딩을 봄"으로 남는다(CoopWorldSaver).</summary>
    public void ServerBeginCredits()
    {
        if (!IsServer || _ledger.State != CoopRunState.Planting)
        {
            return;
        }

        _endingPlaySeconds.Value = EndingClock.Freeze(_endingPlaySeconds.Value, CurrentPlaySeconds);
    }

    /// <summary>서버 전용. 크레딧이 끝나면 엔딩. 걸린 시간을 먼저 넣어야 엔딩 창이 열릴 때 값이 있다(크레딧 시작 때 멈춘 값을 그대로 쓴다).</summary>
    public void ServerEnd()
    {
        if (!IsServer || !_ledger.TryEnd())
        {
            return;
        }

        _endingPlaySeconds.Value = EndingClock.Freeze(_endingPlaySeconds.Value, CurrentPlaySeconds);
        WriteLedger();
    }

#if UNITY_EDITOR
    // 개발용(에디터 전용, 빌드에 없음): 플레이 중 호스트에서 이 컴포넌트를 오른쪽 클릭해 고른다.
    // 숲 나무를 실제로 쓰러뜨리지 않고 판 상태만 바꾼다. 자동 저장되므로 시험이 끝나면 Back To Playing으로 되돌린다.
    [ContextMenu("Dev/Clear Forest (Cleared)")]
    private void DevClearForest()
    {
        if (!IsServer || _ledger.State != CoopRunState.Playing)
        {
            Debug.LogWarning($"[CoopRunSync] 플레이 중 호스트에서, 베는 중(Playing)일 때만 쓸 수 있다(지금 {_ledger.State}).");
            return;
        }

        _ledger.Restore(CoopRunState.Cleared, _ledger.PrestigeCount, _ledger.TreesFelled);
        WriteLedger();
    }

    // 심기 연출을 다시 본다: 다 벴음·엔딩에서 바로 연출을 시작한다(심는 사람은 호스트). 연출 중에는 끝날 때까지 기다린다.
    [ContextMenu("Dev/Replay Planting")]
    private void DevReplayPlanting()
    {
        if (!IsServer || !_ledger.TryRewind(CoopRunState.Cleared))
        {
            Debug.LogWarning($"[CoopRunSync] 플레이 중 호스트에서, 다 벴음·엔딩 상태일 때만 쓸 수 있다(지금 {_ledger.State}). 베는 중이면 Clear Forest를 먼저.");
            return;
        }

        _endingPlaySeconds.Value = 0;
        ServerPlant(NetworkManager.LocalClientId);
    }

    [ContextMenu("Dev/Back To Playing")]
    private void DevBackToPlaying()
    {
        if (!IsServer || !_ledger.TryRewind(CoopRunState.Playing))
        {
            Debug.LogWarning($"[CoopRunSync] 플레이 중 호스트에서, 다 벴음·심기 연출·엔딩 상태일 때만 쓸 수 있다(지금 {_ledger.State}).");
            return;
        }

        _endingPlaySeconds.Value = 0;
        WriteLedger();
    }
#endif

    // 세이브 → 판 상태: 엔딩을 봤으면 엔딩 뒤, 숲을 다 벴으면 세계수를 기다림, REROOT 화면 중이었으면 그 화면, 아니면 베는 중.
    private static CoopRunState RestoredState(CoopWorldData _world)
    {
        if (_world.HasSeenEnding)
        {
            return CoopRunState.Ended;
        }

        if (_world.IsCleared)
        {
            return CoopRunState.Cleared;
        }

        return _world.IsRerooting ? CoopRunState.Rerooting : CoopRunState.Playing;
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
        _endingPlaySecondsView.Value = _endingPlaySeconds.Value;
        _planterView.Value = _planterClientId.Value;
        _plantStartView.Value = _plantStartTime.Value;
        RefreshViews();
    }

    private void HandleDoubleChanged(double _previous, double _current)
    {
        SyncFromNetwork();
    }

    private void HandlePlanterChanged(ulong _previous, ulong _current)
    {
        SyncFromNetwork();
    }

    // 씨앗 강화를 다 샀으면 REROOT를 막는다(SeedUpgradeProgress).
    private void UpdateFinalForest()
    {
        bool _isFinal = _catalog != null && SeedUpgradeProgress.AllOwned(_catalog.Upgrades, _upgrades.GetLevel);
        _ledger.SetFinalForest(_isFinal);
        _finalForestView.Value = _isFinal;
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
