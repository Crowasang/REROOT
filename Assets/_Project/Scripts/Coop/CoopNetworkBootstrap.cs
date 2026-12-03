using System;
using System.Collections.Generic;
using Unity.Netcode;
using VContainer;
using VContainer.Unity;

// 협동 씬이 시작될 때 네트워크 프리팹(플레이어, 목재 조각 등)마다 InjectingPrefabHandler를,
// 씬에 놓인 네트워크 오브젝트(숲, 팀 돈, 분쇄기)마다 ScenePlacedObjectHandler를 건다.
// 두 목록은 CoopLifetimeScope에 직렬화해 둔다. 비어 있어도 된다.
public sealed class CoopNetworkBootstrap : IStartable, IDisposable
{
    private readonly NetworkManager _networkManager;
    private readonly IObjectResolver _resolver;
    private readonly IReadOnlyList<NetworkObject> _prefabs;
    private readonly IReadOnlyList<NetworkObject> _sceneObjects;

    public CoopNetworkBootstrap(NetworkManager _networkManager, IObjectResolver _resolver,
        IReadOnlyList<NetworkObject> _prefabs, IReadOnlyList<NetworkObject> _sceneObjects)
    {
        this._networkManager = _networkManager;
        this._resolver = _resolver;
        this._prefabs = _prefabs;
        this._sceneObjects = _sceneObjects;
    }

    public void Start()
    {
        foreach (NetworkObject _prefab in _prefabs)
        {
            if (_prefab != null)
            {
                _networkManager.PrefabHandler.AddHandler(_prefab, new InjectingPrefabHandler(_resolver, _prefab));
            }
        }

        // 호스트와 참가자 모두 건다. 호스트는 씬에 놓인 해시 그대로 보내고, 참가자는 그 해시로 원래 것을 찾는다.
        foreach (NetworkObject _sceneObject in _sceneObjects)
        {
            if (_sceneObject != null)
            {
                _networkManager.PrefabHandler.AddHandler(_sceneObject, new ScenePlacedObjectHandler(_sceneObject));
            }
        }
    }

    public void Dispose()
    {
        // NetworkManager는 씬을 떠나도 남으므로(DontDestroyOnLoad) 이 씬의 핸들러를 떼어 둔다.
        if (_networkManager == null)
        {
            return;
        }

        foreach (NetworkObject _prefab in _prefabs)
        {
            if (_prefab != null)
            {
                _networkManager.PrefabHandler.RemoveHandler(_prefab);
            }
        }

        foreach (NetworkObject _sceneObject in _sceneObjects)
        {
            if (_sceneObject != null)
            {
                _networkManager.PrefabHandler.RemoveHandler(_sceneObject);
            }
        }

        // 이 씬이 만든 NetworkManager를 함께 없앤다. 남겨 두면 씬을 다시 열 때 NetworkManager가 둘이 되고
        // 싱글톤이 옛 것을 가리킨다. 접속 중이면 먼저 끊는다.
        if (_networkManager.IsListening)
        {
            _networkManager.Shutdown();
        }

        UnityEngine.Object.Destroy(_networkManager.gameObject);
    }
}
