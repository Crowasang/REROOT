using System;
using Cysharp.Threading.Tasks;
using R3;
using VContainer.Unity;

// 메인 화면의 이어하기·처음부터·참가하기와 접속 창을 접속 서비스에 잇는다.
// - 이어하기: 저장된 숲으로 바로 방을 연다. 저장이 있을 때만 보이고 버튼에 저장 요약이 적힌다.
// - 처음부터: 저장이 있으면 확인 창을 먼저 띄운다. 게임 칸과 익힌 조작 기록만 비우고 저장한 뒤 방을 연다(언어·볼륨은 그대로).
// - 참가하기: 참가 코드 창을 연다.
// 접속 중에는 "Connecting..."을 띄우고, 접속되면 협동 씬이 열릴 때까지 그대로 둔다. 끊기면 이유를 보여 준다
// (참가 코드로 들어가려던 참이면 코드 창을 그대로 두어 다시 적을 수 있다). 협동 씬에서 끊겨 돌아왔으면 그 이유를 띄운다.
public sealed class ConnectPresenter : IStartable, IDisposable
{
    public const string CONNECTING = "Connecting...";

    private readonly ITitleView _title;
    private readonly IConnectView _view;
    private readonly IConnectionService _connection;
    private readonly ICoopSession _session;
    private readonly ICoopWorldStore _world;
    private readonly ISaveService _save;
    private readonly ILearnedControls _learnedControls;
    private readonly CoopSettings _settings;
    private readonly CompositeDisposable _disposables = new();
    private bool _isStartingNewGame;
    private bool _isJoining;

    public ConnectPresenter(ITitleView _title, IConnectView _view, IConnectionService _connection, ICoopSession _session,
        ICoopWorldStore _world, ISaveService _save, ILearnedControls _learnedControls, CoopSettings _settings)
    {
        this._title = _title;
        this._view = _view;
        this._connection = _connection;
        this._session = _session;
        this._world = _world;
        this._save = _save;
        this._learnedControls = _learnedControls;
        this._settings = _settings;
    }

    public void Start()
    {
        RefreshSave();
        string _pending = _session.TakePendingMessage();
        if (string.IsNullOrEmpty(_pending))
        {
            _view.Hide();
        }
        else
        {
            ShowStatus(_pending);
        }

        _title.OnContinueClicked.Subscribe(_ => StartHost()).AddTo(_disposables);
        _title.OnNewGameClicked.Subscribe(_ => RequestNewGame()).AddTo(_disposables);
        _title.OnJoinClicked.Subscribe(_ => OpenJoin(string.Empty)).AddTo(_disposables);

        _view.OnNewGameConfirmed.Subscribe(_ => StartNewGame()).AddTo(_disposables);
        _view.OnNewGameCancelled.Subscribe(_ => _view.Hide()).AddTo(_disposables);

        _view.OnJoinClicked.Subscribe(_code =>
        {
            _view.ShowMessage(CONNECTING);
            _connection.StartClient(_code);
        }).AddTo(_disposables);

        _view.OnBackClicked.Subscribe(_ =>
        {
            // 끊으면 OnDisconnected가 창을 다시 열므로 끊은 다음에 닫는다.
            _connection.Shutdown();
            _isStartingNewGame = false;
            _view.Hide();
        }).AddTo(_disposables);

        _connection.OnDisconnected.Subscribe(HandleDisconnected).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    private void HandleDisconnected(string _reason)
    {
        _isStartingNewGame = false;
        RefreshSave();
        if (_isJoining)
        {
            OpenJoin(_reason);
        }
        else
        {
            ShowStatus(_reason);
        }
    }

    private void RequestNewGame()
    {
        if (_world.HasProgress)
        {
            _view.ShowNewGameConfirm();
        }
        else
        {
            StartNewGame();
        }
    }

    // 게임 칸만 비우고 저장한 뒤 방을 연다. 연이어 눌러도 한 번만.
    private void StartNewGame()
    {
        if (_isStartingNewGame)
        {
            return;
        }

        _isStartingNewGame = true;
        _world.ResetWorld();
        _learnedControls.Reset();
        _save.SaveAsync().Forget();
        RefreshSave();
        StartHost();
    }

    private void StartHost()
    {
        ShowStatus(CONNECTING);
        _connection.StartHost();
    }

    private void OpenJoin(string _message)
    {
        _isJoining = true;
        _view.ShowMessage(_message);
        _view.ShowJoin();
    }

    private void ShowStatus(string _message)
    {
        _isJoining = false;
        _view.ShowMessage(_message);
        _view.ShowStatus();
    }

    private void RefreshSave()
    {
        _title.SetSave(TitleSaveSummary.From(_world.Snapshot, _settings.TreeGoal, _settings.ForestLayoutVersion));
    }
}
