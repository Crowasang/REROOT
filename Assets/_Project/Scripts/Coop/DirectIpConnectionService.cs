using System;
using R3;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

// 직접 IP 접속. NetworkManager로 호스트를 열거나 참가하고, 호스트에서는 LobbyRule로 인원을 막는다.
public sealed class DirectIpConnectionService : IConnectionService, IDisposable
{
    // 호스트가 다른 PC의 참가를 받도록 모든 네트워크 카드에서 듣는다.
    private const string LISTEN_ANY = "0.0.0.0";

    private readonly NetworkManager _networkManager;
    private readonly CoopSettings _settings;
    private readonly Subject<Unit> _onConnected = new();
    private readonly Subject<string> _onDisconnected = new();

    private bool _isClientOnly;
    private bool _wasConnected;
    private bool _isLeaving;

    public Observable<Unit> OnConnected => _onConnected;
    public Observable<string> OnDisconnected => _onDisconnected;

    public DirectIpConnectionService(NetworkManager _networkManager, CoopSettings _settings)
    {
        this._networkManager = _networkManager;
        this._settings = _settings;

        _networkManager.NetworkConfig.ConnectionApproval = true;
        _networkManager.ConnectionApprovalCallback = ApproveConnection;
        _networkManager.OnClientConnectedCallback += HandleClientConnected;
        _networkManager.OnClientDisconnectCallback += HandleClientDisconnected;
    }

    private UnityTransport Transport => (UnityTransport)_networkManager.NetworkConfig.NetworkTransport;

    public void StartHost()
    {
        // 방금 나간 뒤 NGO가 정리를 끝내기 전이면 조용히 무시하지 않고 실패로 알려 접속 화면이 "Connecting..."에 멈추지 않게 한다.
        if (_networkManager.IsListening)
        {
            _onDisconnected.OnNext(CoopDisconnectReason.CONNECT_FAILED);
            return;
        }

        Begin(false);
        Transport.SetConnectionData(DirectIpAddress.LOCAL_ADDRESS, _settings.Port, LISTEN_ANY);
        if (!_networkManager.StartHost())
        {
            _onDisconnected.OnNext(CoopDisconnectReason.CONNECT_FAILED);
        }
    }

    public void StartClient(string _input)
    {
        if (_networkManager.IsListening)
        {
            _onDisconnected.OnNext(CoopDisconnectReason.CONNECT_FAILED);
            return;
        }

        Begin(true);
        DirectIpAddress.Parse(_input, _settings.Port, out string _address, out ushort _port);
        Transport.SetConnectionData(_address, _port);
        if (!_networkManager.StartClient())
        {
            _onDisconnected.OnNext(CoopDisconnectReason.CONNECT_FAILED);
        }
    }

    /// <summary>접속을 끊는다. 내가 나간 것은 NGO가 알려 주지 않으므로 빈 이유로 직접 알려 접속 화면이 돌아오게 한다.</summary>
    public void Shutdown()
    {
        // 이미 끊겼거나 끊는 중(호스트가 나가 NGO가 정리하는 중 등)이면 두 번째 알림으로 "Host left"를 지우지 않는다.
        if (!_networkManager.IsListening || _networkManager.ShutdownInProgress)
        {
            return;
        }

        _isLeaving = true;
        _networkManager.Shutdown();
        _onDisconnected.OnNext(CoopDisconnectReason.LOCAL_LEFT);
    }

    public void Dispose()
    {
        // 씬이 닫힐 때 NetworkManager가 먼저 사라졌을 수 있다.
        if (_networkManager != null)
        {
            // 씬을 떠나면 접속도 끝낸다(NetworkManager는 DontDestroyOnLoad라 알아서 끊기지 않는다).
            if (_networkManager.IsListening)
            {
                _isLeaving = true;
                _networkManager.Shutdown();
            }

            _networkManager.ConnectionApprovalCallback = null;
            _networkManager.OnClientConnectedCallback -= HandleClientConnected;
            _networkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
        }

        _onConnected.Dispose();
        _onDisconnected.Dispose();
    }

    private void Begin(bool _clientOnly)
    {
        _isClientOnly = _clientOnly;
        _wasConnected = false;
        _isLeaving = false;
    }

    // 호스트에서만 불린다. 호스트 자신은 항상 받고, 참가자는 자리가 있을 때만 받는다(접속 인원에 호스트 포함).
    private void ApproveConnection(NetworkManager.ConnectionApprovalRequest _request, NetworkManager.ConnectionApprovalResponse _response)
    {
        bool _isHostItself = _request.ClientNetworkId == NetworkManager.ServerClientId;
        bool _approved = _isHostItself || LobbyRule.CanJoin(_networkManager.ConnectedClientsIds.Count, _settings.MaxPlayers);

        _response.Approved = _approved;
        _response.CreatePlayerObject = _approved;
        _response.Reason = _approved ? string.Empty : CoopDisconnectReason.SERVER_FULL;
        _response.Pending = false;
    }

    private void HandleClientConnected(ulong _clientId)
    {
        if (_clientId != _networkManager.LocalClientId)
        {
            return;
        }

        _wasConnected = true;
        _onConnected.OnNext(Unit.Default);
    }

    // 참가자 쪽에서 내가 끊겼을 때만 알린다(호스트에서 다른 참가자가 나간 것, 내가 나간 것은 알리지 않는다).
    private void HandleClientDisconnected(ulong _clientId)
    {
        if (!_isClientOnly || _isLeaving)
        {
            return;
        }

        string _reason = CoopDisconnectReason.Choose(_networkManager.DisconnectReason, _wasConnected);
        _wasConnected = false;
        _onDisconnected.OnNext(_reason);
    }
}
