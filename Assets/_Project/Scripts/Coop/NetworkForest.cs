using System;
using System.Collections.Generic;
using R3;
using Unity.Netcode;
using VContainer;

// 협동 숲(씬 NetworkBehaviour). 호스트가 seed를 뽑아 나누고, 모든 컴퓨터가 같은 seed로 같은 숲을 깐다.
// 같은 seed면 나무 자리와 번호가 같아서 나무를 번호로 주고받을 수 있다.
// 피해 판정은 서버(호스트)만 하고, 결과(번호·피해)를 참가자에게 보내 같은 나무에 같은 피해를 준다.
// 중간에 들어온 사람은 숲을 깐 뒤 서버에 지금 상태(쓰러짐 비트 압축 + 맞은 나무 체력)를 달라고 해서 맞춘다.
public class NetworkForest : NetworkBehaviour, IForestSync
{
    // 스냅샷 조각 크기. Unity Transport 기본 최대 메시지(6KB)보다 작게 둔다.
    private const int SNAPSHOT_PART_BYTES = 4096;

    private readonly NetworkVariable<int> _seed = new();
    private readonly Subject<int> _onTreeFelledOnServer = new();
    // 서버 전용. 이번 세션에서 숲 상태를 이미 보낸 참가자(같은 사람이 계속 요청해 서버를 흔들지 못하게 한다).
    private readonly HashSet<ulong> _snapshotSentTo = new();
    // 참가자 전용. 조각으로 오는 스냅샷을 모으고, 모이는 동안 온 타격을 보관한다.
    private readonly ForestSnapshotAssembler _assembler = new();
    // 이 컴퓨터의 숲이 서버와 맞춰졌는지(로딩 화면이 닫히는 신호). 호스트는 숲을 깔면, 참가자는 스냅샷을 받으면(깨져도) true.
    private readonly ReactiveProperty<bool> _isSynced = new(false);
    // 서버 전용. 한 네트워크 틱 동안 준 타격을 모아 틱마다 덩어리로 보낸다(연쇄로 수백 그루가 맞아도 RPC가 폭증하지 않게).
    private ForestHitBatch _hitBatch;
    private bool _isTickSubscribed;

    private IForest _forest;
    private CoopSettings _settings;
    private ICoopWorldStore _worldStore;
    private IDisposable _felledSubscription;
    private int _spawnedSeed;

    /// <summary>서버에서만 발행한다. 나무가 쓰러지는 순간 그 나무 번호를 한 번만 알린다.</summary>
    public Observable<int> OnTreeFelledOnServer => _onTreeFelledOnServer;

    public ReadOnlyReactiveProperty<bool> IsSynced => _isSynced;

    [Inject]
    public void Construct(IForest _forest, CoopSettings _settings, ICoopWorldStore _worldStore)
    {
        this._forest = _forest;
        this._settings = _settings;
        this._worldStore = _worldStore;
        _hitBatch = new ForestHitBatch(_settings.HitBatchSize);
    }

    public override void OnNetworkSpawn()
    {
        // 서버는 여기서 숲을 정한다: 호스트 세이브에 숲이 있으면 그대로 이어서, 없거나 배치 버전이 다르면 새 seed로.
        // 참가자(중간 참가 포함)는 스폰되기 전에 호스트의 seed를 이미 받아 둔다.
        bool _isRestored = false;
        if (IsServer)
        {
            _snapshotSentTo.Clear();
            NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            NetworkManager.OnClientDisconnectCallback += HandleClientDisconnected;
            _felledSubscription?.Dispose();
            _felledSubscription = _forest.OnTreeFelled.Subscribe(_hit => HandleTreeFelledOnServer(_hit.Index));
            _hitBatch.Clear();
            NetworkManager.NetworkTickSystem.Tick += FlushHits;
            _isTickSubscribed = true;

            ForestSaveData _saved = _worldStore?.Snapshot?.Forest;
            _isRestored = _saved != null && _saved.TryRestore(_forest, _settings.TreeLayoutStage, _settings.ForestLayoutVersion);
            if (_isRestored)
            {
                _spawnedSeed = _saved.Seed;
                _seed.Value = _saved.Seed;
            }
            else
            {
                _seed.Value = UnityEngine.Random.Range(0, int.MaxValue);
            }
        }

        if (!_isRestored)
        {
            SpawnForest(_seed.Value);
        }

        _seed.OnValueChanged += HandleSeedChanged;

        // 숲을 깐 다음에 체력표를 달라고 해야, 받은 체력표가 항상 깔린 숲 위에 덮인다.
        if (!IsServer)
        {
            RequestSnapshotRpc();
        }
        else
        {
            _isSynced.Value = true;
        }
    }

    public override void OnNetworkDespawn()
    {
        _isSynced.Value = false;
        _seed.OnValueChanged -= HandleSeedChanged;
        _felledSubscription?.Dispose();
        _felledSubscription = null;
        UnsubscribeTick();
        UnsubscribeDisconnect();
    }

    public override void OnDestroy()
    {
        _felledSubscription?.Dispose();
        UnsubscribeTick();
        UnsubscribeDisconnect();
        _onTreeFelledOnServer.Dispose();
        _isSynced.Dispose();
        base.OnDestroy();
    }

    /// <summary>서버 전용. 새 seed로 숲을 다시 깐다(지금은 부르는 곳 없음). 참가자는 seed가 바뀌면 같은 숲을 깔고, 중간 참가자는 새 체력표를 받는다.</summary>
    public void ServerRespawn()
    {
        if (!IsServer)
        {
            return;
        }

        int _newSeed = UnityEngine.Random.Range(0, int.MaxValue);
        if (_newSeed == _seed.Value)
        {
            _newSeed = (_newSeed + 1) % int.MaxValue;
        }

        // 먼저 깔아야 seed 변경 알림(서버에서도 온다)이 같은 숲을 두 번 깔지 않는다.
        // 아직 안 보낸 옛 숲 타격은 버린다(새 숲 같은 번호 나무에 잘못 들어가지 않게).
        _hitBatch.Clear();
        _snapshotSentTo.Clear();
        SpawnForest(_newSeed);
        _seed.Value = _newSeed;
    }

    /// <summary>
    /// 서버 전용. 서버에서 준 피해를 참가자에게 알린다(호스트 나무는 이미 맞았으므로 다시 때리지 않는다).
    /// 바로 보내지 않고 묶음에 넣었다가 다음 네트워크 틱에 덩어리로 보낸다.
    /// </summary>
    public void BroadcastHit(int _index, int _damage, bool _isCritical)
    {
        if (!IsServer)
        {
            return;
        }

        _hitBatch.Add(_index, _damage, _isCritical);
    }

    // 서버 전용. 모인 타격을 덩어리마다 RPC 하나로 보낸다.
    private void FlushHits()
    {
        // 혼자면 받을 사람이 없다. 나중에 들어온 사람은 스냅샷으로 지금 숲을 받는다.
        if (NetworkManager.ConnectedClientsIds.Count <= 1)
        {
            _hitBatch.Clear();
            return;
        }

        while (_hitBatch.TryDrainChunk(out int[] _indices, out int[] _packed))
        {
            TreeHitsClientRpc(_indices, _packed);
        }
    }

    private void UnsubscribeTick()
    {
        if (_isTickSubscribed && NetworkManager != null && NetworkManager.NetworkTickSystem != null)
        {
            NetworkManager.NetworkTickSystem.Tick -= FlushHits;
        }

        _isTickSubscribed = false;
    }

    private void UnsubscribeDisconnect()
    {
        if (NetworkManager != null)
        {
            NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
        }
    }

    // 나간 참가자는 다시 들어오면 체력표를 한 번 더 받을 수 있게 기록에서 뺀다.
    private void HandleClientDisconnected(ulong _clientId)
    {
        _snapshotSentTo.Remove(_clientId);
    }

    // 호스트가 seed를 바꾸면 참가자도 같은 새 숲을 깐다(서버는 ServerRespawn에서 이미 깔았다).
    // 옛 숲의 스냅샷을 모으던 중이면 버린다(새 숲은 모두 서 있으므로 스냅샷이 필요 없다).
    private void HandleSeedChanged(int _previous, int _current)
    {
        if (_current != _spawnedSeed)
        {
            _assembler.Reset();
            _assembler.ClearQueuedHits();
            SpawnForest(_current);
            // 새 숲은 모두 서 있어서 스냅샷 없이도 서버와 같다. 받던 옛 스냅샷은 버려지므로 여기서 맞춘 것으로 친다(로딩 화면이 남지 않게).
            _isSynced.Value = true;
        }
    }

    private void SpawnForest(int _seedValue)
    {
        _spawnedSeed = _seedValue;
        _forest.Spawn(_settings.TreeLayoutStage, _seedValue);
    }

    // 서버가 아닌 컴퓨터만 받는다. 서버와 같은 Hit 길로 반영해 체력·쓰러짐과 근처 나무 연출이 함께 맞는다.
    // 스냅샷 조각을 모으는 중이면 보관했다가, 스냅샷을 적용한 뒤 순서대로 적용한다.
    // (첫 조각보다 먼저 온 타격은 서버가 스냅샷을 만들기 전 것이라 스냅샷에 이미 들어 있다. 지금 숲에 적용해도 스냅샷이 덮는다.)
    // 한 틱 동안 모인 타격을 받은 순서대로 적용한다(피해·치명타는 ForestHitBatch.Pack으로 묶여 온다).
    [Rpc(SendTo.NotServer)]
    private void TreeHitsClientRpc(int[] _indices, int[] _packed)
    {
        if (_indices == null || _packed == null)
        {
            return;
        }

        int _count = Math.Min(_indices.Length, _packed.Length);
        for (int i = 0; i < _count; i++)
        {
            ForestHitBatch.Unpack(_packed[i], out int _damage, out bool _isCritical);
            if (_assembler.IsAssembling)
            {
                _assembler.QueueHit(_indices[i], _damage, _isCritical);
                continue;
            }

            _forest.Hit(_indices[i], _damage, _isCritical);
        }
    }

    // 참가자가 숲을 깐 직후 보낸다. 서버는 그 사람에게만 지금 숲 상태를 조각으로 나눠 보낸다.
    [Rpc(SendTo.Server)]
    private void RequestSnapshotRpc(RpcParams _rpcParams = default)
    {
        // 한 참가자에게는 세션당 한 번만 답한다(조작된 클라이언트가 큰 상태를 계속 요청하는 것을 막는다).
        ulong _senderId = _rpcParams.Receive.SenderClientId;
        if (!_snapshotSentTo.Add(_senderId))
        {
            return;
        }

        // 아직 안 보낸 타격은 이미 서버 숲에 들어가 스냅샷에 담기므로, 먼저 보내 스냅샷보다 앞서 도착하게 한다(묶기 전과 같은 순서).
        FlushHits();

        byte[] _blob = ForestSnapshotAssembler.Pack(ForestBitCodec.Encode(_forest.State.GetFelledBits()), _forest.State.Damaged);
        List<byte[]> _parts = ForestSnapshotAssembler.Split(_blob, SNAPSHOT_PART_BYTES);
        for (int _part = 0; _part < _parts.Count; _part++)
        {
            ForestSnapshotPartRpc(_seed.Value, _part, _parts.Count, _parts[_part], RpcTarget.Single(_senderId, RpcTargetUse.Temp));
        }
    }

    // 스냅샷 조각. 다 모이면 연출·이벤트 없이 숲을 서버 상태로 맞추고, 그동안 보관한 타격을 적용한다.
    [Rpc(SendTo.SpecifiedInParams)]
    private void ForestSnapshotPartRpc(int _seedValue, int _part, int _partCount, byte[] _data, RpcParams _rpcParams)
    {
        // 옛 seed 조각(바뀌기 전 숲)은 버린다.
        if (_seedValue != _seed.Value || _partCount <= 0)
        {
            return;
        }

        _assembler.Begin(_seedValue, _partCount);
        if (!_assembler.AddPart(_seedValue, _part, _data) || !_assembler.IsComplete)
        {
            return;
        }

        byte[] _blob = _assembler.Combine();
        _assembler.Reset();
        if (!ForestSnapshotAssembler.TryUnpack(_blob, out byte[] _encodedBits, out Dictionary<int, int> _damaged))
        {
            UnityEngine.Debug.LogWarning("[NetworkForest] 숲 스냅샷이 깨져 서버 상태를 맞추지 못했다.");
            _assembler.ClearQueuedHits();
            // 깨진 스냅샷이어도 로딩 화면은 닫는다(숲은 seed대로 깔려 있고, 다음 타격부터 맞춰진다).
            _isSynced.Value = true;
            return;
        }

        _spawnedSeed = _seedValue;
        byte[] _felledBits = ForestBitCodec.Decode(_encodedBits, (_forest.Grid.SlotCount + 7) / 8);
        _forest.Restore(_settings.TreeLayoutStage, _seedValue, _felledBits, _damaged);

        foreach ((int _index, int _damage, bool _isCritical) in _assembler.TakeQueuedHits())
        {
            _forest.Hit(_index, _damage, _isCritical);
        }

        _isSynced.Value = true;
    }

    private void HandleTreeFelledOnServer(int _index)
    {
        // 한 나무는 ForestState.ApplyDamage가 쓰러뜨릴 때 한 번만 알리므로 따로 막지 않는다.
        if (_index >= 0)
        {
            _onTreeFelledOnServer.OnNext(_index);
        }
    }
}
