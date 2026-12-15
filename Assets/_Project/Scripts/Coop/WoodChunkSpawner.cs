using System;
using System.Collections.Generic;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer.Unity;

// 서버 전용 목재 조각 스포너. 나무가 쓰러지면(모든 연출이 끝난 뒤) 목재를 마지막에 친 사람의 가방에 바로 넣고,
// 가방이 차서 못 담은 만큼만 밑동에서 통나무 조각으로 튀어나오게 한다(친 사람이 나갔으면 전부 조각으로).
// 마지막 강화(WoodToGrinder 스탯)를 사면 가방 대신 분쇄기(IGrindZone.ServerAdd)로 바로 보낸다.
// 바닥 조각 수가 한도를 넘으면 가장 오래된 조각부터 치운다. 참가자(비서버) 컴퓨터에서는 아무것도 하지 않는다.
public sealed class WoodChunkSpawner : IWoodChunkSpawner, IStartable, IDisposable
{
    private readonly NetworkManager _networkManager;
    private readonly NetworkForest _networkForest;
    private readonly IForest _forest;
    private readonly IStatService _stats;
    private readonly CoopSettings _settings;
    private readonly NetworkObject _chunkPrefab;
    private readonly FloorWoodLedger _ledger;
    private readonly TreeFellerLedger _fellers;
    private readonly IGrindZone _grinder;
    private readonly ICrewRoster _crew;
    private readonly List<int> _amounts = new();
    private readonly List<ulong> _clearBuffer = new();
    private int _pendingAmount;
    private readonly CompositeDisposable _disposables = new();

    public WoodChunkSpawner(
        NetworkManager _networkManager,
        NetworkForest _networkForest,
        IForest _forest,
        IStatService _stats,
        CoopSettings _settings,
        NetworkObject _chunkPrefab,
        TreeFellerLedger _fellers,
        IGrindZone _grinder,
        ICrewRoster _crew)
    {
        this._crew = _crew;
        this._fellers = _fellers;
        this._grinder = _grinder;
        this._networkManager = _networkManager;
        this._networkForest = _networkForest;
        this._forest = _forest;
        this._stats = _stats;
        this._settings = _settings;
        this._chunkPrefab = _chunkPrefab;
        _ledger = new FloorWoodLedger(_settings.FloorChunkLimit);
    }

    public void Start()
    {
        _networkForest.OnTreeFelledOnServer.Subscribe(HandleTreeFelled).AddTo(_disposables);

        // NetworkObject id는 서버를 다시 열면 1부터 다시 매겨지므로 장부도 비운다.
        _networkManager.OnServerStarted += ClearLedger;
        _networkManager.OnServerStopped += HandleServerStopped;
    }

    public void Dispose()
    {
        _disposables.Dispose();
        if (_networkManager != null)
        {
            _networkManager.OnServerStarted -= ClearLedger;
            _networkManager.OnServerStopped -= HandleServerStopped;
        }
    }

    public void ServerSpawnWood(int _totalWood, Vector3 _position)
    {
        if (!CanSpawn())
        {
            return;
        }

        WoodDrop.Split(_totalWood, _settings.WoodPerChunk, _amounts);
        foreach (int _amount in _amounts)
        {
            SpawnChunk(_amount, _position);
        }
    }

    public void ServerRelease(WoodChunk _chunk)
    {
        if (_chunk == null || !_chunk.IsSpawned)
        {
            return;
        }

        _ledger.Remove(_chunk.NetworkObjectId);
        _chunk.NetworkObject.Despawn(true);
    }

    public int ServerTakePendingAmount()
    {
        int _taken = _pendingAmount;
        _pendingAmount = 0;
        return _taken;
    }

    public void ServerClearAll()
    {
        if (!CanSpawn())
        {
            return;
        }

        _ledger.TakeAll(_clearBuffer);
        foreach (ulong _id in _clearBuffer)
        {
            DespawnById(_id);
        }

        _clearBuffer.Clear();
    }

    private bool CanSpawn()
    {
        return _networkManager != null && _networkManager.IsServer && _networkManager.IsListening && !_networkManager.ShutdownInProgress;
    }

    private void HandleTreeFelled(int _index)
    {
        TreePlacement _placement = _forest.PlacementOf(_index);
        TreeData _data = _forest.DataFor(_placement);
        if (_data == null)
        {
            return;
        }

        // 인원 보정은 보상량에만 곱한다. 나무 체력은 건드리지 않는다.
        int _players = Mathf.Max(1, _networkManager.ConnectedClientsIds.Count);
        float _scale = PlayerCountScaling.Multiplier(_players, _settings.RewardPerExtraPlayer);
        // 먼 나무일수록 보상이 크다(IForest.RewardFor = 나무 보상 × 거리 배율).
        int _wood = Mathf.RoundToInt(_stats.Evaluate(StatType.WoodGain, _forest.RewardFor(_placement)) * _scale);
        // 행운 수확: 확률로 목재 두 배
        _wood = ChanceRoll.DoubleIf(_wood, _stats.Evaluate(StatType.DoubleWoodChance, 0f), UnityEngine.Random.value);
        // 마지막에 친 사람을 먼저 꺼낸다. 일꾼이 벴으면 늘 일꾼 가방, 플레이어는 마지막 강화가 있으면 분쇄기로 바로 보낸다.
        bool _hasFeller = _fellers.TryTake(_index, out ulong _fellerId);
        bool _isCrew = _hasFeller && CrewIds.TryGetSlot(_fellerId, out _);
        bool _woodToGrinder = FinalSweep.SendsWoodToGrinder(_stats.Evaluate(StatType.WoodToGrinder, 0f));
        switch (FellerRoute.For(_isCrew, _woodToGrinder))
        {
            case FellerRouteKind.CrewBackpack:
                // 일꾼이 사라졌으면 바닥에 떨군다.
                if (_crew.TryGet(_fellerId, out ICrewMember _member))
                {
                    _wood -= _member.ServerAddAll(_wood);
                }

                break;
            case FellerRouteKind.Grinder:
                _wood -= _grinder.ServerAdd(_wood);
                break;
            default:
                _wood -= _hasFeller ? GiveToPlayer(_fellerId, _wood) : 0;
                break;
        }

        if (_wood > 0)
        {
            ServerSpawnWood(_wood, _placement.Position);
        }
    }

    // 마지막에 친 플레이어 가방에 전부 넣고(용량을 넘어도) 담은 양을 돌려준다. 그 사람이 나갔으면 0(바닥에 떨군다).
    private int GiveToPlayer(ulong _clientId, int _wood)
    {
        if (!_networkManager.ConnectedClients.TryGetValue(_clientId, out NetworkClient _client)
            || _client.PlayerObject == null
            || !_client.PlayerObject.TryGetComponent(out PlayerBackpack _backpack))
        {
            return 0;
        }

        return _backpack.ServerAddAll(_wood);
    }

    // 밑동 둘레 작은 원 안에서 살짝 위에 만들고, 바깥쪽 + 위쪽으로 튀어나가게 한다.
    private void SpawnChunk(int _amount, Vector3 _basePosition)
    {
        Vector2 _scatter = UnityEngine.Random.insideUnitCircle;
        Vector3 _outward = new Vector3(_scatter.x, 0f, _scatter.y);
        Vector3 _position = _basePosition + _outward * _settings.ChunkScatterRadius + Vector3.up * _settings.ChunkSpawnHeight;
        Quaternion _rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);

        // 조각이 스폰되는 도중(OnNetworkSpawn)에 양을 가져가 정하므로 스폰 직전에 맡겨 둔다.
        _pendingAmount = _amount;
        NetworkObject _spawned = _chunkPrefab.InstantiateAndSpawn(_networkManager, NetworkManager.ServerClientId, true, false, false, _position, _rotation);
        if (_spawned == null || !_spawned.TryGetComponent(out WoodChunk _chunk))
        {
            return;
        }

        Vector3 _direction = _outward.sqrMagnitude > 0.0001f ? _outward.normalized : UnityEngine.Random.onUnitSphere;
        _direction.y = 0f;
        Vector3 _velocity = _direction * (_settings.ChunkLaunchOutward * UnityEngine.Random.Range(0.5f, 1f)) + Vector3.up * _settings.ChunkLaunchUp;
        _chunk.ServerLaunch(_amount, _velocity);

        ulong? _evicted = _ledger.Add(_spawned.NetworkObjectId);
        if (_evicted.HasValue)
        {
            DespawnById(_evicted.Value);
        }
    }

    private void DespawnById(ulong _networkObjectId)
    {
        if (_networkManager.SpawnManager.SpawnedObjects.TryGetValue(_networkObjectId, out NetworkObject _object) && _object.IsSpawned)
        {
            _object.Despawn(true);
        }
    }

    private void ClearLedger()
    {
        _ledger.Clear();
        _fellers.Clear();
    }

    private void HandleServerStopped(bool _wasHost)
    {
        _ledger.Clear();
    }
}
