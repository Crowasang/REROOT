using System;
using Cysharp.Threading.Tasks;
using R3;
using Unity.Netcode;
using VContainer.Unity;

// 호스트 세이브 시점(협동 씬, 호스트만). 불러오기는 서버가 스폰될 때 TeamUpgradeSync(돈·강화), CoopRunSync(판 기록), NetworkForest(숲)가 한다.
// - 세션 중 최신 값을 ICoopWorldStore에 걸어 두어, 언제 저장하든(게임 종료 포함) 지금 값이 들어간다.
// - CoopSettings.AutoSaveSeconds마다, 강화를 사거나 판 상태가 바뀐 직후(1초 모아서) 저장한다.
// - 게임을 끄면 접속이 먼저 닫히고 저장은 그 뒤라서, 접속이 닫히기 직전 값을 받아 둔다(종료 저장이 그 값을 쓴다).
// - 나가기 직전 저장은 LeavePresenter가 한다(끊으면 판 기록이 처음 값으로 돌아가므로 끊기 전에).
// 호스트가 아니게 되면(끊긴 뒤) 값을 주지 않아 마지막 저장 값이 남는다.
public sealed class CoopWorldSaver : IStartable, IDisposable
{
    private static readonly TimeSpan CHANGE_DELAY = TimeSpan.FromSeconds(1);

    private readonly ICoopWorldStore _store;
    private readonly ISaveService _save;
    private readonly IConnectionService _connection;
    private readonly Wallet _wallet;
    private readonly UpgradeService _upgrades;
    private readonly ICoopRun _run;
    private readonly CoopSettings _settings;
    private readonly IForest _forest;
    private readonly ITutorial _tutorial;
    private readonly IGrindZone _grindZone;
    private readonly NetworkManager _networkManager;
    private readonly CompositeDisposable _disposables = new();

    public CoopWorldSaver(
        ICoopWorldStore _store,
        ISaveService _save,
        IConnectionService _connection,
        Wallet _wallet,
        UpgradeService _upgrades,
        ICoopRun _run,
        CoopSettings _settings,
        IForest _forest,
        ITutorial _tutorial,
        IGrindZone _grindZone,
        NetworkManager _networkManager)
    {
        this._store = _store;
        this._save = _save;
        this._connection = _connection;
        this._wallet = _wallet;
        this._upgrades = _upgrades;
        this._run = _run;
        this._settings = _settings;
        this._forest = _forest;
        this._tutorial = _tutorial;
        this._grindZone = _grindZone;
        this._networkManager = _networkManager;
    }

    public void Start()
    {
        if (!_connection.IsHost)
        {
            return;
        }

        _store.SetSource(Capture);
        _networkManager.OnPreShutdown += _store.PullLatest;

        Observable.Interval(TimeSpan.FromSeconds(_settings.AutoSaveSeconds))
            .Subscribe(_ => Save())
            .AddTo(_disposables);

        Observable.Merge(
                _upgrades.OnLevelChanged.AsUnitObservable(),
                _run.State.Skip(1).AsUnitObservable(),
                _run.EndingPlaySeconds.Skip(1).AsUnitObservable())
            .Debounce(CHANGE_DELAY)
            .Subscribe(_ => Save())
            .AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
        if (_networkManager != null)
        {
            _networkManager.OnPreShutdown -= _store.PullLatest;
        }

        _store.ClearSource();
    }

    private void Save()
    {
        if (_connection.IsHost)
        {
            _save.SaveAsync().Forget();
        }
    }

    // 지금 팀 지갑·강화·판 기록. 끊긴 뒤에는 null(마지막 저장 값을 그대로 둔다).
    private CoopWorldData Capture()
    {
        if (!_connection.IsHost)
        {
            return null;
        }

        SaveData _team = new();
        _wallet.Write(_team);
        _upgrades.Write(_team);
        CoopWorldData _world = CoopWorldData.From(_team, CoopRunStates.SavedTreesFelled(_run.State.CurrentValue, _run.EndingPlaySeconds.CurrentValue, _run.TreesFelled.CurrentValue));
        _world.PlaySeconds = _run.CurrentPlaySeconds;
        _world.HasSeenEnding = CoopRunStates.SavesAsEnded(_run.State.CurrentValue, _run.EndingPlaySeconds.CurrentValue);
        _world.IsCleared = CoopRunStates.SavesAsCleared(_run.State.CurrentValue);
        // 튜토리얼을 아직 되살리기 전이면 마지막 저장 값을 그대로 둔다.
        _world.TutorialStep = _tutorial.IsRestored ? _tutorial.StepIndex.CurrentValue : _store.Snapshot?.TutorialStep ?? 0;
        _world.TutorialProgress = _tutorial.IsRestored ? _tutorial.Progress.CurrentValue : _store.Snapshot?.TutorialProgress ?? 0;
        // 숲을 아직 깔기 전이면 마지막 저장 숲을 그대로 둔다.
        _world.GrinderWood = _grindZone.ServerSavedStored ?? _store.Snapshot?.GrinderWood ?? 0;
        _world.Forest = _forest.Stage != null ? ForestSaveData.From(_forest, _settings.ForestLayoutVersion) : _store.Snapshot?.Forest;
        return _world;
    }
}
