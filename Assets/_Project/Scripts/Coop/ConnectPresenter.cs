using System;
using Cysharp.Threading.Tasks;
using R3;
using VContainer.Unity;

// 접속 화면과 접속 서비스를 잇는다. 누르면 "Connecting..."을 띄우고, 접속되면 화면을 닫고, 끊기면 다시 열어 이유를 보여 준다.
// Back을 누르면 메인 화면(TitleScene)으로 돌아간다.
public sealed class ConnectPresenter : IStartable, IDisposable
{
    public const string CONNECTING = "Connecting...";

    private readonly IConnectView _view;
    private readonly IConnectionService _connection;
    private readonly ISceneLoader _sceneLoader;
    private readonly CompositeDisposable _disposables = new();

    public ConnectPresenter(IConnectView _view, IConnectionService _connection, ISceneLoader _sceneLoader)
    {
        this._sceneLoader = _sceneLoader;
        this._view = _view;
        this._connection = _connection;
    }

    public void Start()
    {
        _view.ShowMessage(string.Empty);
        _view.Show();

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

        _view.OnBackClicked.Subscribe(_ => _sceneLoader.LoadAsync(SceneId.Title).Forget()).AddTo(_disposables);

        _connection.OnConnected.Subscribe(_ => _view.Hide()).AddTo(_disposables);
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
