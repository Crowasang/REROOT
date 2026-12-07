using System;
using System.Collections.Generic;
using R3;
using Unity.Netcode;
using VContainer;

// 협동 숲(씬 NetworkBehaviour). 호스트가 seed를 뽑아 나누고, 모든 컴퓨터가 같은 seed로 같은 숲을 깐다.
// 같은 seed면 나무 자리와 번호가 같아서 나무를 번호로 주고받을 수 있다.
// 피해 판정은 서버(호스트)만 하고, 결과(번호·피해)를 참가자에게 보내 같은 나무에 같은 피해를 준다.
// 중간에 들어온 사람은 숲을 깐 뒤 서버에 지금 체력표를 달라고 해서 맞춘다.
public class NetworkForest : NetworkBehaviour
{
    private readonly NetworkVariable<int> _seed = new();
    private readonly FelledGuard _felledGuard = new();
    private readonly Subject<int> _onTreeFelledOnServer = new();
    // 서버 전용. 이번 세션에서 체력표를 이미 보낸 참가자(같은 사람이 계속 요청해 서버를 흔들지 못하게 한다).
    private readonly HashSet<ulong> _snapshotSentTo = new();

    private IForest _forest;
    private CoopSettings _settings;
    private IDisposable _felledSubscription;
    private int _spawnedSeed;

    /// <summary>서버에서만 발행한다. 나무가 쓰러지는 연출까지 끝났을 때 그 나무 번호를 한 번만 알린다.</summary>
    public Observable<int> OnTreeFelledOnServer => _onTreeFelledOnServer;

    [Inject]
    public void Construct(IForest _forest, CoopSettings _settings)
    {
        this._forest = _forest;
        this._settings = _settings;
    }

    public override void OnNetworkSpawn()
    {
        // 서버는 여기서 seed를 정한다. 참가자(중간 참가 포함)는 스폰되기 전에 호스트의 값을 이미 받아 둔다.
        if (IsServer)
        {
            _snapshotSentTo.Clear();
            NetworkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            NetworkManager.OnClientDisconnectCallback += HandleClientDisconnected;
            _seed.Value = UnityEngine.Random.Range(0, int.MaxValue);
            _felledSubscription?.Dispose();
            _felledSubscription = _forest.OnTreeFelled.Subscribe(HandleTreeFelledOnServer);
        }

        SpawnForest(_seed.Value);
        _seed.OnValueChanged += HandleSeedChanged;

        // 숲을 깐 다음에 체력표를 달라고 해야, 받은 체력표가 항상 깔린 숲 위에 덮인다.
        if (!IsServer)
        {
            RequestSnapshotRpc();
        }
    }

    public override void OnNetworkDespawn()
    {
        _seed.OnValueChanged -= HandleSeedChanged;
        _felledSubscription?.Dispose();
        _felledSubscription = null;
        UnsubscribeDisconnect();
    }

    public override void OnDestroy()
    {
        _felledSubscription?.Dispose();
        UnsubscribeDisconnect();
        _onTreeFelledOnServer.Dispose();
        base.OnDestroy();
    }

    /// <summary>서버 전용. 새 seed로 숲을 다시 깐다(REROOT). 참가자는 seed가 바뀌면 같은 숲을 깔고, 중간 참가자는 새 체력표를 받는다.</summary>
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
        _snapshotSentTo.Clear();
        SpawnForest(_newSeed);
        _seed.Value = _newSeed;
    }

    /// <summary>서버 전용. 서버에서 준 피해를 참가자에게 알린다(호스트 나무는 이미 맞았으므로 다시 때리지 않는다).</summary>
    public void BroadcastHit(int _index, int _damage, bool _isCritical)
    {
        if (!IsServer)
        {
            return;
        }

        TreeHitClientRpc(_index, _damage, _isCritical);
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

    // REROOT로 호스트가 seed를 바꾸면 참가자도 같은 새 숲을 깐다(서버는 ServerRespawn에서 이미 깔았다).
    private void HandleSeedChanged(int _previous, int _current)
    {
        if (_current != _spawnedSeed)
        {
            SpawnForest(_current);
        }
    }

    private void SpawnForest(int _seedValue)
    {
        _felledGuard.Clear();
        _spawnedSeed = _seedValue;
        _forest.Spawn(_settings.TreeLayoutStage, _seedValue);
    }

    // 서버가 아닌 컴퓨터만 받는다. 기존 TakeDamage를 그대로 써서 흔들림·쓰러짐 연출과 체력이 함께 맞는다.
    [Rpc(SendTo.NotServer)]
    private void TreeHitClientRpc(int _index, int _damage, bool _isCritical)
    {
        Trees _tree = _forest.GetAt(_index);
        if (_tree != null)
        {
            _tree.TakeDamage(_damage);
        }
    }

    // 참가자가 숲을 깐 직후 보낸다. 서버는 그 사람에게만 지금 체력표를 보낸다.
    [Rpc(SendTo.Server)]
    private void RequestSnapshotRpc(RpcParams _rpcParams = default)
    {
        // 한 참가자에게는 세션당 한 번만 답한다(조작된 클라이언트가 큰 체력표를 계속 요청하는 것을 막는다).
        ulong _senderId = _rpcParams.Receive.SenderClientId;
        if (!_snapshotSentTo.Add(_senderId))
        {
            return;
        }

        int _count = _forest.SpawnedCount;
        int[] _hp = new int[_count];
        for (int i = 0; i < _count; i++)
        {
            // 쓰러진 나무는 0(쓰러지는 중인 나무도 체력이 이미 0이다).
            Trees _tree = _forest.GetAt(i);
            _hp[i] = _tree != null ? _tree.CurrentHp : 0;
        }

        ForestSnapshotClientRpc(_seed.Value, _hp, RpcTarget.Single(_senderId, RpcTargetUse.Temp));
    }

    // 체력표를 받은 참가자만 실행한다. 연출·이벤트 없이 체력을 맞추고, 0인 나무는 바로 치운다.
    [Rpc(SendTo.SpecifiedInParams)]
    private void ForestSnapshotClientRpc(int _seedValue, int[] _hp, RpcParams _rpcParams)
    {
        if (_seedValue != _spawnedSeed)
        {
            SpawnForest(_seedValue);
        }

        int _count = Math.Min(_hp.Length, _forest.SpawnedCount);
        for (int i = 0; i < _count; i++)
        {
            // 서버보다 체력이 많은 나무만 맞춘다(그 사이 이미 받은 타격으로 더 낮아진 나무는 건드리지 않는다).
            Trees _tree = _forest.GetAt(i);
            if (_tree != null && _hp[i] < _tree.CurrentHp)
            {
                _forest.SetHealthWithoutEffects(i, _hp[i]);
            }
        }
    }

    private void HandleTreeFelledOnServer(Trees _tree)
    {
        int _index = _forest.IndexOf(_tree);
        if (_index >= 0 && _felledGuard.TryMark(_index))
        {
            _onTreeFelledOnServer.OnNext(_index);
        }
    }
}
