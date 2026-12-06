using System;
using R3;
using VContainer.Unity;

// 메인 화면의 협동 접속 창과 접속 서비스를 잇는다. 창은 메인 화면의 "Play Together"가 연다.
// Host·Join을 누르면 "Connecting..."을 띄우고, 접속되면 협동 씬이 열릴 때까지 그대로 둔다. 끊기면 이유를 보여 준다.
// 협동 씬에서 끊겨 돌아왔으면(호스트가 나감 등) 그 이유와 함께 창을 연다. Back은 접속을 멈추고 창을 닫는다.
public sealed class ConnectPresenter : IStartable, IDisposable
{
    public const string CONNECTING = "Connecting...";

    private readonly IConnectView _view;
    private readonly IConnectionService _connection;
    private readonly ICoopSession _session;
    private readonly CompositeDisposable _disposables = new();

    public ConnectPresenter(IConnectView _view, IConnectionService _connection, ICoopSession _session)
    {
        this._view = _view;
        this._connection = _connection;
        this._session = _session;
    }

    public void Start()
    {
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
            _view.Show();
            _view.ShowMessage(_reason);
        }).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
