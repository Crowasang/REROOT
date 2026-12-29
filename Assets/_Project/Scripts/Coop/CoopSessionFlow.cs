using System;
using Cysharp.Threading.Tasks;
using R3;
using VContainer.Unity;

// 협동 세션의 씬 흐름(Root). 메인 화면에서 호스트가 접속되면 협동 씬을 NGO로 불러온다(참가자는 NGO가 따라 불러온다).
// 협동 씬에서 끊기면(나가기, 호스트 종료 등) 이유를 맡겨 두고 메인 화면으로 돌아간다. 메인 화면의 접속 창이 그 이유를 띄운다.
public sealed class CoopSessionFlow : ICoopSession, IStartable, IDisposable
{
    private readonly IConnectionService _connection;
    private readonly ICoopSceneSwitcher _switcher;
    private readonly ISceneLoader _sceneLoader;
    private readonly CompositeDisposable _disposables = new();
    private string _pendingMessage = string.Empty;
    // 접속은 됐고 협동 씬이 아직 다 열리지 않았는지
    private bool _isEntering;

    public CoopSessionFlow(IConnectionService _connection, ICoopSceneSwitcher _switcher, ISceneLoader _sceneLoader)
    {
        this._connection = _connection;
        this._switcher = _switcher;
        this._sceneLoader = _sceneLoader;
    }

    public void Start()
    {
        _connection.OnConnected.Subscribe(_ =>
        {
            _isEntering = true;
            if (_connection.IsHost)
            {
                _switcher.LoadCoopScene();
            }
        }).AddTo(_disposables);

        _connection.OnDisconnected.Subscribe(_reason =>
        {
            bool _wasEntering = _isEntering;
            _isEntering = false;
            if (!_switcher.IsInCoopScene)
            {
                // 메인 화면에서 실패한 것은 접속 창이 바로 띄운다. 협동 씬을 불러오는 도중에 끊겼으면 그 씬이 열린 뒤
                // CoopSceneGuard가 메인 화면으로 돌려보내므로, 새로 열린 접속 창이 띄울 이유를 맡겨 둔다.
                if (_wasEntering)
                {
                    _pendingMessage = _reason ?? string.Empty;
                }

                return;
            }

            _pendingMessage = _reason ?? string.Empty;
            _sceneLoader.LoadAsync(SceneId.Title).Forget();
        }).AddTo(_disposables);
    }

    public string TakePendingMessage()
    {
        string _message = _pendingMessage;
        _pendingMessage = string.Empty;
        return _message;
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
