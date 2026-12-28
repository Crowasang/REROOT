using System;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 협동 판 흐름(씬 NetworkBehaviour). 규칙은 CoopRunLedger(순수)가 정하고, 서버가 그 값을 NetworkVariable로 모두에게 나눈다.
// 벤 나무 수 → 숲을 다 벴음 → 세계수 심기 연출 → 엔딩. 환생(REROOT)은 없다(씨앗은 유물 나무가 준다, RelicSeedRewarder).
public class CoopRunSync : NetworkBehaviour, ICoopRun
{
    private readonly NetworkVariable<CoopRunState> _state = new();
    private readonly NetworkVariable<int> _treesFelled = new();
    private readonly ReactiveProperty<CoopRunState> _stateView = new(CoopRunState.Playing);
    private readonly ReactiveProperty<int> _treesFelledView = new(0);
    private readonly NetworkVariable<double> _endingPlaySeconds = new();
    private readonly ReactiveProperty<double> _endingPlaySecondsView = new(0d);
    // 심기 연출: 심는 사람(마지막에 세계수를 친 사람)과 시작 서버 시각(초). 모든 컴퓨터가 이 시각 기준으로 같은 장면을 재생한다.
    private readonly NetworkVariable<ulong> _planterClientId = new();
    private readonly NetworkVariable<double> _plantStartTime = new();
    private readonly ReactiveProperty<ulong> _planterView = new(0);
    private readonly ReactiveProperty<double> _plantStartView = new(0d);

    private CoopSettings _coopSettings;
    private NetworkForest _networkForest;
    private IConnectionService _connection;
    private ICoopWorldStore _worldStore;
    private CoopRunLedger _ledger;
    private IDisposable _felledSubscription;
    private IForest _forest;
    private PlayClock _clock;

    public ReadOnlyReactiveProperty<CoopRunState> State => _stateView;
    public ReadOnlyReactiveProperty<int> TreesFelled => _treesFelledView;
    public ReadOnlyReactiveProperty<double> EndingPlaySeconds => _endingPlaySecondsView;
    public ReadOnlyReactiveProperty<ulong> PlanterClientId => _planterView;
    public ReadOnlyReactiveProperty<double> PlantStartTime => _plantStartView;
    public double CurrentPlaySeconds => _clock != null ? _clock.Total(Time.realtimeSinceStartupAsDouble) : _endingPlaySecondsView.Value;
    // NetworkBehaviour.IsHost와 이름이 겹치므로 인터페이스로만 드러낸다(프레젠터는 ICoopRun으로 읽는다).
    bool ICoopRun.IsHost => _connection != null && _connection.IsHost;

    [Inject]
    public void Construct(
        NetworkForest _networkForest,
        IConnectionService _connection,
        ICoopWorldStore _worldStore,
        CoopSettings _coopSettings,
        IForest _forest)
    {
        this._forest = _forest;
        this._networkForest = _networkForest;
        this._connection = _connection;
        this._worldStore = _worldStore;
        this._coopSettings = _coopSettings;
        _ledger = new CoopRunLedger();
        RefreshViews();
    }

    public override void OnNetworkSpawn()
    {
        _state.OnValueChanged += HandleStateChanged;
        _treesFelled.OnValueChanged += HandleIntChanged;
        _endingPlaySeconds.OnValueChanged += HandleDoubleChanged;
        _planterClientId.OnValueChanged += HandlePlanterChanged;
        _plantStartTime.OnValueChanged += HandleDoubleChanged;

        if (IsServer)
        {
            // 호스트 세이브에서 판 기록(벤 나무 수·다 벴음·엔딩)을 이어받는다. 세이브가 없으면 처음부터.
            // 저장된 숲을 이어 깔 수 없으면(NetworkForest가 새 숲을 깐다) 벤 수도 0부터.
            _ledger = new CoopRunLedger();
            CoopWorldData _world = _worldStore.Snapshot;
            _ledger.Restore(RestoredState(_world, _coopSettings.ForestLayoutVersion), _world.RestoredTreesFelled(_coopSettings.ForestLayoutVersion));
            // 플레이 시간은 호스트가 방을 연 동안 센다.
            _clock = new PlayClock(_world.PlaySeconds, Time.realtimeSinceStartupAsDouble);
            _endingPlaySeconds.Value = _world.HasSeenEnding ? _world.PlaySeconds : 0d;
            WriteLedger();
            _felledSubscription?.Dispose();
            _felledSubscription = _networkForest.OnTreeFelledOnServer.Subscribe(_ => HandleTreeFelled());
        }

        SyncFromNetwork();
    }

    public override void OnNetworkDespawn()
    {
        _state.OnValueChanged -= HandleStateChanged;
        _treesFelled.OnValueChanged -= HandleIntChanged;
        _endingPlaySeconds.OnValueChanged -= HandleDoubleChanged;
        _planterClientId.OnValueChanged -= HandlePlanterChanged;
        _plantStartTime.OnValueChanged -= HandleDoubleChanged;
        _clock = null;
        _endingPlaySecondsView.Value = 0d;
        _felledSubscription?.Dispose();
        _felledSubscription = null;

        // 나간 뒤 로비 화면에 지난 판의 상태(엔딩 등)가 남지 않게 처음 값으로 돌린다.
        _ledger = new CoopRunLedger();
        RefreshViews();
    }

    public override void OnDestroy()
    {
        _felledSubscription?.Dispose();
        _endingPlaySecondsView.Dispose();
        _planterView.Dispose();
        _plantStartView.Dispose();
        _stateView.Dispose();
        _treesFelledView.Dispose();
        base.OnDestroy();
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

        _ledger.Restore(CoopRunState.Cleared, _ledger.TreesFelled);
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

    // 세이브 → 판 상태: 엔딩을 봤으면 엔딩 뒤, 숲을 다 벴으면 세계수를 기다림, 아니면 베는 중(옛 세이브의 REROOT 화면도 베는 중).
    private static CoopRunState RestoredState(CoopWorldData _world, int _layoutVersion)
    {
        if (_world.HasSeenEnding)
        {
            return CoopRunState.Ended;
        }

        if (_world.RestoredCleared(_layoutVersion))
        {
            return CoopRunState.Cleared;
        }

        return CoopRunState.Playing;
    }

    // 서버 전용. 규칙 상태를 모두에게 보낸다.
    private void WriteLedger()
    {
        _state.Value = _ledger.State;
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

    // 참가자는 받은 값으로 규칙을 맞춘다. 서버는 규칙이 원본이다.
    private void SyncFromNetwork()
    {
        if (!IsServer)
        {
            _ledger.Restore(_state.Value, _treesFelled.Value);
        }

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

    private void RefreshViews()
    {
        _treesFelledView.Value = _ledger.TreesFelled;
        // 상태는 마지막에 바꿔, 상태를 보고 화면이 열릴 때 나무 수가 이미 새 값이게 한다.
        _stateView.Value = _ledger.State;
    }
}
