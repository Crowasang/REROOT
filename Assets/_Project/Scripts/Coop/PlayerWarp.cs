using System;
using R3;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

// 목재 순간이동(Q). 씨앗 강화(WarpUnlock)로 열리면, Q를 눌러 가방 목재를 분쇄기가 받을 수 있는 만큼 바로 넣는다.
// 판정은 서버만 한다. 대기 시간이 끝나는 서버 시각과 열림 여부는 NetworkVariable로 모두에게 보인다(HUD가 남은 초를 그린다).
// 풀에서 다시 꺼내 쓰므로 입력은 CoopPlayer가 스폰마다 Bind/Unbind 한다.
[RequireComponent(typeof(PlayerBackpack))]
public class PlayerWarp : NetworkBehaviour
{
    private readonly NetworkVariable<bool> _isUnlocked = new();
    private readonly NetworkVariable<double> _readyAt = new();
    private readonly ReactiveProperty<bool> _isUnlockedView = new(false);
    private readonly ReactiveProperty<double> _readyAtView = new(0d);
    private readonly Cooldown _cooldown = new();

    private PlayerBackpack _backpack;
    private IStatService _stats;
    private IGrindZone _grindZone;
    private CoopSettings _settings;
    private SkillEffects _effects;
    private IDisposable _statsSubscription;
    private InputAction _warpAction;

    /// <summary>모든 화면용. 순간이동이 열렸는지(호스트가 정한다)</summary>
    public ReadOnlyReactiveProperty<bool> IsUnlockedView => _isUnlockedView;

    /// <summary>모든 화면용. 다시 쓸 수 있게 되는 서버 시각(NetworkManager.ServerTime 기준)</summary>
    public ReadOnlyReactiveProperty<double> ReadyAtView => _readyAtView;

    private void Awake()
    {
        _backpack = GetComponent<PlayerBackpack>();
    }

    [Inject]
    public void Construct(IStatService _stats, IGrindZone _grindZone, CoopSettings _settings, SkillEffects _effects)
    {
        this._stats = _stats;
        this._grindZone = _grindZone;
        this._settings = _settings;
        this._effects = _effects;
    }

    public override void OnNetworkSpawn()
    {
        _isUnlocked.OnValueChanged += HandleUnlockedChanged;
        _readyAt.OnValueChanged += HandleReadyAtChanged;

        if (IsServer)
        {
            // 풀에서 다시 꺼낸 플레이어도 바로 쓸 수 있게 시작한다.
            _cooldown.Start(0d, 0f);
            _readyAt.Value = 0d;
            WriteUnlocked();
            _statsSubscription?.Dispose();
            _statsSubscription = _stats.OnChanged.Subscribe(_ => WriteUnlocked());
        }

        _isUnlockedView.Value = _isUnlocked.Value;
        _readyAtView.Value = _readyAt.Value;
    }

    public override void OnNetworkDespawn()
    {
        _isUnlocked.OnValueChanged -= HandleUnlockedChanged;
        _readyAt.OnValueChanged -= HandleReadyAtChanged;
        _statsSubscription?.Dispose();
        _statsSubscription = null;
        Unbind();
    }

    public override void OnDestroy()
    {
        Unbind();
        _statsSubscription?.Dispose();
        _isUnlockedView.Dispose();
        _readyAtView.Dispose();
        base.OnDestroy();
    }

    /// <summary>내 플레이어일 때 Warp 액션을 받기 시작한다.</summary>
    public void Bind(InputAction _warpAction)
    {
        Unbind();
        this._warpAction = _warpAction;
        _warpAction.performed += HandleWarp;
    }

    public void Unbind()
    {
        if (_warpAction == null)
        {
            return;
        }

        _warpAction.performed -= HandleWarp;
        _warpAction = null;
    }

    // 커서가 잠겨 있을 때(메뉴가 닫혀 있을 때)만 보낸다. 열림·대기 시간 검사는 서버가 다시 한다.
    private void HandleWarp(InputAction.CallbackContext _context)
    {
        if (Cursor.lockState != CursorLockMode.Locked || !_isUnlocked.Value)
        {
            return;
        }

        WarpServerRpc();
    }

    [Rpc(SendTo.Server)]
    private void WarpServerRpc(RpcParams _rpcParams = default)
    {
        if (_rpcParams.Receive.SenderClientId != OwnerClientId || !_isUnlocked.Value)
        {
            return;
        }

        double _now = NetworkManager.ServerTime.Time;
        if (!_cooldown.IsReady(_now))
        {
            return;
        }

        // 분쇄기가 받을 수 있는 만큼만 꺼낸다. 넘치는 목재는 가방에 남는다. 하나도 못 넣었으면 대기 시간을 쓰지 않는다.
        int _amount = Mathf.Min(_backpack.Count.Value, _grindZone.ServerFreeSpace);
        if (_amount <= 0)
        {
            return;
        }

        int _taken = _backpack.ServerTake(_amount);
        int _added = _grindZone.ServerAdd(_taken);
        if (_added <= 0)
        {
            return;
        }

        _cooldown.Start(_now, _stats.Evaluate(StatType.WarpCooldown, _settings.WarpCooldownSeconds));
        _readyAt.Value = _now + _cooldown.Remaining(_now);
        _effects.PlayWarp(transform.position, _grindZone.DropPoint);
    }

    private void WriteUnlocked()
    {
        _isUnlocked.Value = _stats.Evaluate(StatType.WarpUnlock, 0f) >= 1f;
    }

    private void HandleUnlockedChanged(bool _previous, bool _current)
    {
        _isUnlockedView.Value = _current;
    }

    private void HandleReadyAtChanged(double _previous, double _current)
    {
        _readyAtView.Value = _current;
    }
}
