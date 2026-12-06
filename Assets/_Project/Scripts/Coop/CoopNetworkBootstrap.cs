using System;
using System.Collections.Generic;
using Unity.Netcode;
using VContainer;

// 협동 씬이 열릴 때 네트워크 프리팹(플레이어, 목재 조각 등)마다 InjectingPrefabHandler를 걸고, 씬이 닫힐 때 뗀다.
// 참가자는 씬을 다 불러오자마자 NGO가 다른 사람의 플레이어를 만들므로, 컨테이너를 만드는 그 자리(빌드 콜백)에서 건다.
// NetworkManager는 Root에 살아 있으므로 없애지 않는다. 씬에 놓인 네트워크 오브젝트는 NGO 씬 관리가 맞춰 준다.
public sealed class CoopNetworkBootstrap : IDisposable
{
    private readonly NetworkManager _networkManager;
    private readonly IObjectResolver _resolver;
    private readonly IReadOnlyList<NetworkObject> _prefabs;

    public CoopNetworkBootstrap(NetworkManager _networkManager, IObjectResolver _resolver, IReadOnlyList<NetworkObject> _prefabs)
    {
        this._networkManager = _networkManager;
        this._resolver = _resolver;
        this._prefabs = _prefabs;
    }

    public void AddHandlers()
    {
        foreach (NetworkObject _prefab in _prefabs)
        {
            if (_prefab != null)
            {
                _networkManager.PrefabHandler.AddHandler(_prefab, new InjectingPrefabHandler(_resolver, _prefab));
            }
        }
    }

    public void Dispose()
    {
        // 게임을 끌 때는 NetworkManager가 먼저 사라졌을 수 있다.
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
    }
}
