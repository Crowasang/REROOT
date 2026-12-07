using System;
using System.Collections.Generic;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer.Unity;

// 서버 전용 운반 드론 관리자. 강화(HaulerCount)가 바뀔 때마다 드론 수를 맞추고(환생으로 강화가 초기화되면 0대),
// 드론마다 어느 플레이어를 맡았는지 들고 있어 두 드론이 같은 사람에게 가지 않게 한다.
public sealed class HaulerFleet : IStartable, IDisposable
{
    private readonly NetworkManager _networkManager;
    private readonly IStatService _stats;
    private readonly IGrindZone _grindZone;
    private readonly NetworkObject _dronePrefab;
    private readonly List<HaulerDrone> _drones = new();
    private readonly Dictionary<HaulerDrone, PlayerBackpack> _claims = new();
    private readonly List<PlayerBackpack> _backpacks = new();
    private readonly List<int> _counts = new();
    private readonly List<bool> _claimed = new();
    private readonly CompositeDisposable _disposables = new();

    public HaulerFleet(NetworkManager _networkManager, IStatService _stats, IGrindZone _grindZone, NetworkObject _dronePrefab)
    {
        this._networkManager = _networkManager;
        this._stats = _stats;
        this._grindZone = _grindZone;
        this._dronePrefab = _dronePrefab;
    }

    public void Start()
    {
        _stats.OnChanged.Subscribe(_ => Sync()).AddTo(_disposables);
        _networkManager.OnServerStopped += HandleServerStopped;
        Sync();
    }

    public void Dispose()
    {
        _disposables.Dispose();
        if (_networkManager != null)
        {
            _networkManager.OnServerStopped -= HandleServerStopped;
        }
    }

    /// <summary>서버 전용. 다른 드론이 맡지 않은 사람 중 가방이 가장 많은 사람을 맡긴다. 없으면 null.</summary>
    public PlayerBackpack ServerClaimTarget(HaulerDrone _drone)
    {
        ServerRelease(_drone);
        _backpacks.Clear();
        _counts.Clear();
        _claimed.Clear();
        foreach (NetworkClient _client in _networkManager.ConnectedClientsList)
        {
            if (_client.PlayerObject == null || !_client.PlayerObject.TryGetComponent(out PlayerBackpack _backpack) || !_backpack.IsSpawned)
            {
                continue;
            }

            _backpacks.Add(_backpack);
            _counts.Add(_backpack.Count.Value);
            _claimed.Add(_claims.ContainsValue(_backpack));
        }

        int _index = HaulerTargeting.Pick(_counts, _claimed);
        if (_index < 0)
        {
            return null;
        }

        _claims[_drone] = _backpacks[_index];
        return _backpacks[_index];
    }

    /// <summary>서버 전용. 드론이 맡은 사람을 놓는다(가져왔거나, 대상이 사라졌거나, 드론이 사라질 때).</summary>
    public void ServerRelease(HaulerDrone _drone)
    {
        _claims.Remove(_drone);
    }

    private bool IsServerRunning()
    {
        return _networkManager != null && _networkManager.IsServer && _networkManager.IsListening && !_networkManager.ShutdownInProgress;
    }

    private void Sync()
    {
        if (!IsServerRunning() || _dronePrefab == null)
        {
            return;
        }

        _drones.RemoveAll(_drone => _drone == null || !_drone.IsSpawned);
        int _wanted = Mathf.Max(0, Mathf.FloorToInt(_stats.Evaluate(StatType.HaulerCount, 0f)));
        while (_drones.Count < _wanted)
        {
            NetworkObject _spawned = _dronePrefab.InstantiateAndSpawn(_networkManager, NetworkManager.ServerClientId, true, false, false, _grindZone.DropPoint, Quaternion.identity);
            if (_spawned == null || !_spawned.TryGetComponent(out HaulerDrone _drone))
            {
                return;
            }

            _drones.Add(_drone);
        }

        while (_drones.Count > _wanted)
        {
            HaulerDrone _drone = _drones[_drones.Count - 1];
            _drones.RemoveAt(_drones.Count - 1);
            ServerRelease(_drone);
            _drone.NetworkObject.Despawn(true);
        }
    }

    // 서버를 닫으면 NGO가 드론을 치우므로 목록만 비운다.
    private void HandleServerStopped(bool _wasHost)
    {
        _drones.Clear();
        _claims.Clear();
    }
}
