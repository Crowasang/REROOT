using System;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using R3;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

// 참가 코드 접속(Unity Relay). 호스트가 방을 열면 Relay가 6자 코드를 주고, 친구는 그 코드로 인터넷 너머에서 참가한다.
// Unity Gaming Services에 익명 로그인한 뒤 Relay 자리를 받아 NetworkManager의 전송 계층에 적고 호스트·참가를 시작한다.
// 호스트에서는 LobbyRule로 인원을 막는다. 씬을 넘어 유지되도록 Root에 있고, 협동 씬 이동은 CoopSessionFlow가 맡는다. 프로젝트가 Unity Cloud에 연결되어 있지 않으면 "Online service unavailable"을 알린다.
public sealed class RelayConnectionService : IConnectionService, IDisposable
{
    // 같은 PC에서 여러 개를 띄워도(Multiplayer Play Mode 가상 플레이어) 서로 다른 익명 계정이 되도록 실행마다 새 프로필을 쓴다.
    private static readonly string PROFILE = "p" + Guid.NewGuid().ToString("N").Substring(0, 20);

    private readonly NetworkManager _networkManager;
    private readonly CoopSettings _settings;
    private readonly Subject<Unit> _onConnected = new();
    private readonly Subject<string> _onDisconnected = new();
    private readonly ReactiveProperty<string> _joinCode = new(string.Empty);
    // 로그인·Relay 자리를 받는 동안의 접속 시도. Back이나 게임 종료로 취소한다.
    private readonly ConnectAttempt _attempt = new();

    // 진행 중인 로그인. 취소하고 바로 다시 접속해도 로그인을 겹쳐 부르지 않게 함께 기다린다.
    private Task _signIn;
    private bool _isClientOnly;
    private bool _wasConnected;
    private bool _isLeaving;
    private string _pendingCode = string.Empty;

    public Observable<Unit> OnConnected => _onConnected;
    public Observable<string> OnDisconnected => _onDisconnected;
    public ReadOnlyReactiveProperty<string> JoinCode => _joinCode;
    public bool IsHost => _networkManager.IsHost;

    public RelayConnectionService(NetworkManager _networkManager, CoopSettings _settings)
    {
        this._networkManager = _networkManager;
        this._settings = _settings;

        _networkManager.NetworkConfig.ConnectionApproval = true;
        _networkManager.ConnectionApprovalCallback = ApproveConnection;
        _networkManager.OnClientConnectedCallback += HandleClientConnected;
        _networkManager.OnClientDisconnectCallback += HandleClientDisconnected;
        _networkManager.OnTransportFailure += HandleTransportFailure;
    }

    private UnityTransport Transport => (UnityTransport)_networkManager.NetworkConfig.NetworkTransport;

    public void StartHost()
    {
        if (TryBegin(false, out CancellationToken _token))
        {
            StartHostAsync(_token).Forget();
        }
    }

    public void StartClient(string _input)
    {
        if (TryBegin(true, out CancellationToken _token))
        {
            StartClientAsync(_input, _token).Forget();
        }
    }

    /// <summary>접속을 끊거나 준비 중인 접속을 취소한다. 내가 나간 것은 NGO가 알려 주지 않으므로 빈 이유로 직접 알려 접속 화면이 돌아오게 한다.</summary>
    public void Shutdown()
    {
        if (_attempt.Cancel())
        {
            _pendingCode = string.Empty;
            _onDisconnected.OnNext(CoopDisconnectReason.LOCAL_LEFT);
            return;
        }

        // 이미 끊겼거나 끊는 중(호스트가 나가 NGO가 정리하는 중 등)이면 두 번째 알림으로 "Host left"를 지우지 않는다.
        if (!_networkManager.IsListening || _networkManager.ShutdownInProgress)
        {
            return;
        }

        _isLeaving = true;
        _joinCode.Value = string.Empty;
        _networkManager.Shutdown();
        _onDisconnected.OnNext(CoopDisconnectReason.LOCAL_LEFT);
    }

    public void Dispose()
    {
        _attempt.Dispose();

        // 게임을 끌 때 NetworkManager가 먼저 사라졌을 수 있다.
        if (_networkManager != null)
        {
            // 게임을 끌 때 접속도 끝낸다.
            if (_networkManager.IsListening)
            {
                _isLeaving = true;
                _networkManager.Shutdown();
            }

            _networkManager.ConnectionApprovalCallback = null;
            _networkManager.OnClientConnectedCallback -= HandleClientConnected;
            _networkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            _networkManager.OnTransportFailure -= HandleTransportFailure;
        }

        _onConnected.Dispose();
        _onDisconnected.Dispose();
        _joinCode.Dispose();
    }

    private async UniTaskVoid StartHostAsync(CancellationToken _token)
    {
        string _failReason = null;
        try
        {
            if (!await SignInAsync(_token))
            {
                _failReason = CoopDisconnectReason.SERVICE_UNAVAILABLE;
                return;
            }

            // 호스트는 Relay 자리 수에 들어가지 않는다.
            int _maxConnections = Math.Max(1, _settings.MaxPlayers - 1);
            Allocation _allocation = await RelayService.Instance.CreateAllocationAsync(_maxConnections).AsUniTask().AttachExternalCancellation(_token);
            string _code = await RelayService.Instance.GetJoinCodeAsync(_allocation.AllocationId).AsUniTask().AttachExternalCancellation(_token);

            _token.ThrowIfCancellationRequested();
            Transport.SetRelayServerData(_allocation.ToRelayServerData(RelayProtocol.Default));
            _pendingCode = global::JoinCode.Normalize(_code);
            if (!_networkManager.StartHost())
            {
                _failReason = CoopDisconnectReason.CONNECT_FAILED;
            }
        }
        catch (OperationCanceledException)
        {
            // Back을 눌렀거나(Shutdown이 이미 알렸다) 게임을 껐다.
        }
        catch (Exception _exception)
        {
            Debug.LogWarning($"[RelayConnectionService] 방을 열지 못함: {_exception.Message}");
            _failReason = CoopDisconnectReason.CONNECT_FAILED;
        }
        finally
        {
            Finish(_token, _failReason);
        }
    }

    private async UniTaskVoid StartClientAsync(string _input, CancellationToken _token)
    {
        string _failReason = null;
        try
        {
            string _code = global::JoinCode.Normalize(_input);
            if (!global::JoinCode.IsValid(_code))
            {
                _failReason = CoopDisconnectReason.WRONG_CODE;
                return;
            }

            if (!await SignInAsync(_token))
            {
                _failReason = CoopDisconnectReason.SERVICE_UNAVAILABLE;
                return;
            }

            JoinAllocation _allocation = await RelayService.Instance.JoinAllocationAsync(_code).AsUniTask().AttachExternalCancellation(_token);
            _token.ThrowIfCancellationRequested();
            Transport.SetRelayServerData(_allocation.ToRelayServerData(RelayProtocol.Default));
            _pendingCode = _code;
            if (!_networkManager.StartClient())
            {
                _failReason = CoopDisconnectReason.CONNECT_FAILED;
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (RelayServiceException _exception) when (_exception.Reason == RelayExceptionReason.JoinCodeNotFound
                                                        || _exception.Reason == RelayExceptionReason.InvalidRequest)
        {
            _failReason = CoopDisconnectReason.WRONG_CODE;
        }
        catch (Exception _exception)
        {
            Debug.LogWarning($"[RelayConnectionService] 참가하지 못함: {_exception.Message}");
            _failReason = CoopDisconnectReason.CONNECT_FAILED;
        }
        finally
        {
            Finish(_token, _failReason);
        }
    }

    // 접속 준비를 시작한다. 준비 중이거나 접속 중이면(버튼을 연달아 누름) 하던 접속을 그대로 두고 무시한다.
    // 방금 나간 뒤 NGO가 정리를 끝내기 전이면 실패로 알려 접속 화면이 "Connecting..."에 멈추지 않게 한다.
    private bool TryBegin(bool _clientOnly, out CancellationToken _token)
    {
        _token = default;
        if (_attempt.IsRunning)
        {
            return false;
        }

        if (_networkManager.IsListening)
        {
            if (_networkManager.ShutdownInProgress)
            {
                _onDisconnected.OnNext(CoopDisconnectReason.CONNECT_FAILED);
            }

            return false;
        }

        _token = _attempt.Begin();
        _isClientOnly = _clientOnly;
        _wasConnected = false;
        _isLeaving = false;
        _pendingCode = string.Empty;
        return true;
    }

    // 시도를 끝내고, 실패했으면 이유를 알린다. 취소된 시도는 아무것도 알리지 않는다.
    private void Finish(CancellationToken _token, string _reason)
    {
        if (!_attempt.End(_token) || _reason == null)
        {
            return;
        }

        _pendingCode = string.Empty;
        _onDisconnected.OnNext(_reason);
    }

    // Unity Gaming Services를 켜고 익명으로 로그인한다. 프로젝트가 Unity Cloud에 연결되지 않았거나 인터넷이 없으면 false.
    private async UniTask<bool> SignInAsync(CancellationToken _token)
    {
        try
        {
            if (_signIn == null || _signIn.IsCompleted)
            {
                _signIn = SignInToServicesAsync();
            }

            await _signIn.AsUniTask().AttachExternalCancellation(_token);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception _exception)
        {
            Debug.LogWarning($"[RelayConnectionService] Unity Gaming Services 로그인 실패(Unity Cloud 프로젝트 연결·인터넷 확인): {_exception.Message}");
            return false;
        }
    }

    private static async Task SignInToServicesAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync(new InitializationOptions().SetProfile(PROFILE));
        }

        // IsSignedIn은 로그인이 만료돼도 true라, 오래 켜 두거나 절전에서 깨면 다시 로그인하지 않아 접속이 계속 실패한다.
        if (!AuthenticationService.Instance.IsAuthorized)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    // 호스트에서만 불린다. 호스트 자신은 항상 받고, 참가자는 자리가 있을 때만 받는다(접속 인원에 호스트 포함).
    private void ApproveConnection(NetworkManager.ConnectionApprovalRequest _request, NetworkManager.ConnectionApprovalResponse _response)
    {
        bool _isHostItself = _request.ClientNetworkId == NetworkManager.ServerClientId;
        bool _approved = _isHostItself || LobbyRule.CanJoin(_networkManager.ConnectedClientsIds.Count, _settings.MaxPlayers);

        _response.Approved = _approved;
        // 플레이어는 협동 씬을 다 불러온 뒤 CoopPlayerSpawner가 만든다(접속은 메인 화면에서 하므로).
        _response.CreatePlayerObject = false;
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
        _joinCode.Value = _pendingCode;
        _onConnected.OnNext(Unit.Default);
    }

    // 전송 계층이 죽음(인터넷 끊김, 절전 뒤 Relay 자리 만료). NGO는 이걸 알린 바로 뒤 스스로 끄고 호스트에게는 다른 알림을 주지 않는다.
    // 아직 접속이 살아 있는 지금 알려야 메인 화면으로 가기 전 저장이 온전하다. 시작하다 실패한 것은 StartHost/StartClient가 false로 알린다.
    private void HandleTransportFailure()
    {
        if (_attempt.IsRunning || _isLeaving)
        {
            return;
        }

        // 뒤따라오는 끊김 콜백이 이유를 덮어쓰지 않게 한다.
        _isLeaving = true;
        _joinCode.Value = string.Empty;
        _onDisconnected.OnNext(_wasConnected ? CoopDisconnectReason.CONNECTION_LOST : CoopDisconnectReason.CONNECT_FAILED);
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
        _joinCode.Value = string.Empty;
        _onDisconnected.OnNext(_reason);
    }
}
