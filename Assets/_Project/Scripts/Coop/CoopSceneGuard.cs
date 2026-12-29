using Cysharp.Threading.Tasks;
using Unity.Netcode;
using VContainer.Unity;

// 협동 씬은 메인 화면에서 접속한 뒤에만 들어온다. 접속 없이 열리면(에디터에서 바로 실행 등) 메인 화면으로 보낸다.
public sealed class CoopSceneGuard : IStartable
{
    private readonly NetworkManager _networkManager;
    private readonly ISceneLoader _sceneLoader;

    public CoopSceneGuard(NetworkManager _networkManager, ISceneLoader _sceneLoader)
    {
        this._networkManager = _networkManager;
        this._sceneLoader = _sceneLoader;
    }

    public void Start()
    {
        if (!_networkManager.IsListening)
        {
            _sceneLoader.LoadAsync(SceneId.Title).Forget();
        }
    }
}
