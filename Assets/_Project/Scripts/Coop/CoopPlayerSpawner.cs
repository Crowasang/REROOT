using System;
using Unity.Netcode;
using VContainer.Unity;

// 협동 씬에서 서버(호스트)가 플레이어를 만든다. 접속은 메인 화면에서 하므로 NGO가 접속 순간에 만들지 않게 하고(승인에서 끈다),
// 호스트는 씬이 열릴 때, 참가자는 협동 씬을 다 불러왔을 때(중간 참가 포함) 만든다. 자리는 CoopPlayer가 스폰 뒤에 스스로 잡는다.
public sealed class CoopPlayerSpawner : IStartable, IDisposable
{
    private readonly NetworkManager _networkManager;
    private readonly NetworkObject _playerPrefab;
    private bool _isSubscribed;

    public CoopPlayerSpawner(NetworkManager _networkManager, NetworkObject _playerPrefab)
    {
        this._networkManager = _networkManager;
        this._playerPrefab = _playerPrefab;
    }

    public void Start()
    {
        if (!_networkManager.IsServer)
        {
            return;
        }

        _networkManager.SceneManager.OnSynchronizeComplete += SpawnFor;
        _isSubscribed = true;
        SpawnFor(_networkManager.LocalClientId);
    }

    public void Dispose()
    {
        if (_isSubscribed && _networkManager != null && _networkManager.SceneManager != null)
        {
            _networkManager.SceneManager.OnSynchronizeComplete -= SpawnFor;
        }

        _isSubscribed = false;
    }

    private void SpawnFor(ulong _clientId)
    {
        // 이미 있거나(다시 동기화) 그사이 나간 사람은 건너뛴다.
        if (!_networkManager.ConnectedClients.TryGetValue(_clientId, out NetworkClient _client) || _client.PlayerObject != null)
        {
            return;
        }

        _playerPrefab.InstantiateAndSpawn(_networkManager, _clientId, destroyWithScene: true, isPlayerObject: true);
    }
}
