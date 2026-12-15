using System.Collections.Generic;
using R3;
using Unity.Netcode;

// 엔딩 크레딧 건너뛰기 표(씬 NetworkBehaviour). 서버가 표를 모으고(계산은 SkipVote) 표 수·접속자 수를 NetworkVariable로 나눈다.
// 접속·끊김 때 다시 세므로, 표를 낸 사람이 나가거나 늦게 들어와도 숫자가 맞다.
public class CreditsSkipSync : NetworkBehaviour, ICreditsSkip
{
    private readonly NetworkVariable<int> _votes = new();
    private readonly NetworkVariable<int> _players = new();
    private readonly ReactiveProperty<int> _votesView = new(0);
    private readonly ReactiveProperty<int> _playersView = new(0);
    private readonly SkipVote _vote = new();

    public ReadOnlyReactiveProperty<int> Votes => _votesView;
    public ReadOnlyReactiveProperty<int> Players => _playersView;
    public bool IsAllVoted => IsServer && _vote.AllVoted(Connected);

    private IReadOnlyCollection<ulong> Connected => NetworkManager.ConnectedClientsIds;

    public override void OnNetworkSpawn()
    {
        _votes.OnValueChanged += HandleVotesChanged;
        _players.OnValueChanged += HandlePlayersChanged;
        if (IsServer)
        {
            NetworkManager.OnClientConnectedCallback += HandleClientChanged;
            NetworkManager.OnClientDisconnectCallback += HandleClientChanged;
            Recount();
        }

        _votesView.Value = _votes.Value;
        _playersView.Value = _players.Value;
    }

    public override void OnNetworkDespawn()
    {
        _votes.OnValueChanged -= HandleVotesChanged;
        _players.OnValueChanged -= HandlePlayersChanged;
        if (IsServer && NetworkManager != null)
        {
            NetworkManager.OnClientConnectedCallback -= HandleClientChanged;
            NetworkManager.OnClientDisconnectCallback -= HandleClientChanged;
        }
    }

    public override void OnDestroy()
    {
        _votesView.Dispose();
        _playersView.Dispose();
        base.OnDestroy();
    }

    public void RequestSkip()
    {
        if (IsSpawned)
        {
            SkipRpc();
        }
    }

    public void ServerReset()
    {
        if (!IsServer)
        {
            return;
        }

        _vote.Clear();
        Recount();
    }

    [Rpc(SendTo.Server)]
    private void SkipRpc(RpcParams _params = default)
    {
        _vote.Add(_params.Receive.SenderClientId);
        Recount();
    }

    private void HandleClientChanged(ulong _clientId)
    {
        Recount();
    }

    private void Recount()
    {
        _votes.Value = _vote.Count(Connected);
        _players.Value = Connected.Count;
    }

    private void HandleVotesChanged(int _previous, int _current)
    {
        _votesView.Value = _current;
    }

    private void HandlePlayersChanged(int _previous, int _current)
    {
        _playersView.Value = _current;
    }
}
