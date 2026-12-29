using System;
using Cysharp.Threading.Tasks;
using R3;
using VContainer.Unity;

// 메인 화면의 협동 접속 창과 접속 서비스를 잇는다. 창은 메인 화면의 "Play"가 연다.
// Host·Join을 누르면 "Connecting..."을 띄우고, 접속되면 협동 씬이 열릴 때까지 그대로 둔다. 끊기면 이유를 보여 준다.
// 협동 씬에서 끊겨 돌아왔으면(호스트가 나감 등) 그 이유와 함께 창을 연다. Back은 접속을 멈추고 창을 닫는다.
// 세이브에 이어할 게 있으면 호스트 버튼이 Continue(이어하기)가 되고 New Game(처음부터)이 보인다.
// New Game은 확인 창의 Start 뒤에 세이브의 게임 칸과 익힌 조작 기록만 비우고 저장한 다음 호스트를 연다(언어·볼륨은 그대로).
public sealed class ConnectPresenter : IStartable, IDisposable
{
    public const string CONNECTING = "Connecting...";

    private readonly IConnectView _view;
    private readonly IConnectionService _connection;
    private readonly ICoopSession _session;
    private readonly ICoopWorldStore _world;
    private readonly ISaveService _save;
    private readonly ILearnedControls _learnedControls;
    private readonly CompositeDisposable _disposables = new();
    private bool _isStartingNewGame;

    public ConnectPresenter(IConnectView _view, IConnectionService _connection, ICoopSession _session,
        ICoopWorldStore _world, ISaveService _save, ILearnedControls _learnedControls)
    {
        this._view = _view;
        this._connection = _connection;
        this._session = _session;
        this._world = _world;
        this._save = _save;
        this._learnedControls = _learnedControls;
    }

    public void Start()
    {
        _view.SetHasSave(_world.HasProgress);
        _view.HideNewGameConfirm();
        string _pending = _session.TakePendingMessage();
        _view.ShowMessage(_pending);
        if (string.IsNullOrEmpty(_pending))
        {
            _view.Hide();
        }
        else
        {
            _view.Show();
        }

        _view.OnHostClicked.Subscribe(_ =>
        {
            _view.ShowMessage(CONNECTING);
            _connection.StartHost();
        }).AddTo(_disposables);

        _view.OnNewGameClicked.Subscribe(_ => _view.ShowNewGameConfirm()).AddTo(_disposables);
        _view.OnNewGameCancelled.Subscribe(_ => _view.HideNewGameConfirm()).AddTo(_disposables);
        _view.OnNewGameConfirmed.Subscribe(_ => StartNewGame()).AddTo(_disposables);

        _view.OnJoinClicked.Subscribe(_code =>
        {
            _view.ShowMessage(CONNECTING);
            _connection.StartClient(_code);
        }).AddTo(_disposables);

        _view.OnBackClicked.Subscribe(_ =>
        {
            // 끊으면 OnDisconnected가 창을 다시 열므로 끊은 다음에 닫는다.
            _connection.Shutdown();
            _view.Hide();
        }).AddTo(_disposables);

        _connection.OnDisconnected.Subscribe(_reason =>
        {
            // 접속에 실패하면 다시 누를 수 있다(게임 칸은 이미 비었으니 Host 하나만 보인다).
            _isStartingNewGame = false;
            _view.SetHasSave(_world.HasProgress);
            _view.Show();
            _view.ShowMessage(_reason);
        }).AddTo(_disposables);
    }

    // 확인 창의 Start: 게임 칸만 비우고 저장한 뒤 호스트를 연다. 연이어 눌러도 한 번만.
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
        _view.HideNewGameConfirm();
        _view.ShowMessage(CONNECTING);
        _connection.StartHost();
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
