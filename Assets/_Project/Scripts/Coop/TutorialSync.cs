using System;
using System.Collections.Generic;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 팀 튜토리얼(씬 NetworkBehaviour). 규칙은 TutorialLedger(순수)가 정하고, 서버가 숲·분쇄기·강화 신호를 세어 팀 돈 보상을 넣고
// 단계·진행을 NetworkVariable로 모두에게 나눈다. 진행은 호스트 세이브(CoopWorldData.Tutorial*)에서 이어받는다.
public class TutorialSync : NetworkBehaviour, ITutorial
{
    private readonly NetworkVariable<int> _step = new();
    private readonly NetworkVariable<int> _progress = new();
    private readonly ReactiveProperty<int> _stepView = new(0);
    private readonly ReactiveProperty<int> _progressView = new(0);
    private readonly Subject<long> _onRewarded = new();

    private TutorialSettings _settings;
    private NetworkForest _networkForest;
    private IGrindZone _grindZone;
    private IUpgradeService _upgrades;
    private IWallet _wallet;
    private ICoopWorldStore _worldStore;
    private TutorialLedger _ledger;
    private IDisposable _serverSubscriptions;

    public IReadOnlyList<TutorialStep> Steps => _settings != null ? _settings.Steps : Array.Empty<TutorialStep>();
    public ReadOnlyReactiveProperty<int> StepIndex => _stepView;
    public ReadOnlyReactiveProperty<int> Progress => _progressView;
    public bool IsRestored { get; private set; }
    public Observable<long> OnRewarded => _onRewarded;

    [Inject]
    public void Construct(TutorialSettings _settings, NetworkForest _networkForest, IGrindZone _grindZone,
        IUpgradeService _upgrades, IWallet _wallet, ICoopWorldStore _worldStore)
    {
        this._settings = _settings;
        this._networkForest = _networkForest;
        this._grindZone = _grindZone;
        this._upgrades = _upgrades;
        this._wallet = _wallet;
        this._worldStore = _worldStore;
    }

    public override void OnNetworkSpawn()
    {
        _step.OnValueChanged += HandleChanged;
        _progress.OnValueChanged += HandleChanged;

        if (IsServer)
        {
            _ledger = new TutorialLedger(Steps);
            CoopWorldData _world = _worldStore.Snapshot;
            _ledger.Restore(_world.TutorialStep, _world.TutorialProgress);
            Write();
            IsRestored = true;

            // 분쇄기에 넣은 총량이 늘어난 만큼 넣기로 센다(안에 든 양은 갈기가 빠르면 안 늘어서 쓰지 않는다).
            _serverSubscriptions = Disposable.Combine(
                _networkForest.OnTreeFelledOnServer.Subscribe(_ => Record(TutorialGoal.FellTrees, 1)),
                _grindZone.FedTotalView.Pairwise()
                    .Where(_pair => _pair.Current > _pair.Previous)
                    .Subscribe(_pair => Record(TutorialGoal.FeedWood, (int)System.Math.Min(int.MaxValue, _pair.Current - _pair.Previous))),
                _upgrades.OnLevelChanged
                    .Where(_upgrade => _upgrades.GetLevel(_upgrade) > 0)
                    .Subscribe(_ => Record(TutorialGoal.BuyUpgrade, 1)));
        }

        SyncViews();
    }

    public override void OnNetworkDespawn()
    {
        _step.OnValueChanged -= HandleChanged;
        _progress.OnValueChanged -= HandleChanged;
        _serverSubscriptions?.Dispose();
        _serverSubscriptions = null;
        IsRestored = false;
    }

    public override void OnDestroy()
    {
        _serverSubscriptions?.Dispose();
        _onRewarded.Dispose();
        _stepView.Dispose();
        _progressView.Dispose();
        base.OnDestroy();
    }

    private void Record(TutorialGoal _goal, int _amount)
    {
        long _reward = _ledger.Record(_goal, _amount);
        Write();
        if (_reward > 0)
        {
            _wallet.AddWood(_reward);
            RewardRpc(_reward);
        }
    }

    private void Write()
    {
        _step.Value = _ledger.StepIndex;
        _progress.Value = _ledger.Progress;
    }

    [Rpc(SendTo.Everyone)]
    private void RewardRpc(long _reward)
    {
        // 단계가 바뀐 뒤에 알리도록 값을 먼저 맞춘다.
        SyncViews();
        _onRewarded.OnNext(_reward);
    }

    private void HandleChanged(int _previous, int _current)
    {
        SyncViews();
    }

    private void SyncViews()
    {
        _stepView.Value = _step.Value;
        _progressView.Value = _progress.Value;
    }
}
