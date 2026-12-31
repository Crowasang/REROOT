using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 목재 회수(누르지 않는 스킬). 골드 강화로 비율(WarpShare)이 0보다 커지면 열리고, 서버가 일정 시간(WarpCooldown)마다 가방 최대치의 그 비율만큼을(든 양까지만) 분쇄기로 보낸다.
// 다음에 보낼 시각만 그 플레이어에게 알려, HUD의 가방 글자 밑 얇은 막대가 차오르게 한다(CoopHudPresenter). 누르는 스킬이 아니라 스킬 칸은 없다.
[RequireComponent(typeof(PlayerBackpack))]
public class PlayerWarp : NetworkBehaviour, ICooldownSkill
{
    // 간격이 0이 되어도 매 프레임 보내지 않는다.
    private const float MIN_SECONDS = 1f;

    // 막대는 자기 화면에만 있으므로 그 플레이어에게만 보낸다. 열림보다 시각이 먼저 닿게 이 순서로 둔다.
    private readonly NetworkVariable<double> _nextAt = new(0d, NetworkVariableReadPermission.Owner);
    private readonly NetworkVariable<bool> _isUnlocked = new(false, NetworkVariableReadPermission.Owner);
    private readonly ReactiveProperty<double> _nextAtView = new(0d);
    private readonly ReactiveProperty<bool> _isUnlockedView = new(false);

    private PlayerBackpack _backpack;
    private IStatService _stats;
    private IGrindZone _grindZone;
    private CoopSettings _settings;
    private SkillEffects _effects;
    private IDisposable _statsSubscription;
    private CancellationTokenSource _deliverCts;

    public ReadOnlyReactiveProperty<bool> IsUnlockedView => _isUnlockedView;

    /// <summary>다음에 목재를 보낼 서버 시각.</summary>
    public ReadOnlyReactiveProperty<double> ReadyAtView => _nextAtView;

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
        _nextAt.OnValueChanged += HandleNextAtChanged;
        _isUnlocked.OnValueChanged += HandleUnlockedChanged;

        if (IsServer)
        {
            StartOrStop();
            _statsSubscription?.Dispose();
            _statsSubscription = _stats.OnChanged.Subscribe(_ => StartOrStop());
        }

        _nextAtView.Value = _nextAt.Value;
        _isUnlockedView.Value = _isUnlocked.Value;
    }

    public override void OnNetworkDespawn()
    {
        _nextAt.OnValueChanged -= HandleNextAtChanged;
        _isUnlocked.OnValueChanged -= HandleUnlockedChanged;
        _statsSubscription?.Dispose();
        _statsSubscription = null;
        StopDelivering();
    }

    public override void OnDestroy()
    {
        StopDelivering();
        _statsSubscription?.Dispose();
        _nextAtView.Dispose();
        _isUnlockedView.Dispose();
        base.OnDestroy();
    }

    private void HandleNextAtChanged(double _previous, double _current)
    {
        _nextAtView.Value = _current;
    }

    private void HandleUnlockedChanged(bool _previous, bool _current)
    {
        _isUnlockedView.Value = _current;
    }

    private void StartOrStop()
    {
        bool _isOpen = _stats.Evaluate(StatType.WarpShare, 0f) > 0f;
        if (!_isOpen)
        {
            StopDelivering();
        }
        else if (_deliverCts == null)
        {
            _deliverCts = new CancellationTokenSource();
            DeliverAsync(_deliverCts.Token).Forget();
        }

        _isUnlocked.Value = _isOpen;
    }

    // 간격은 한 번 보낼 때마다 다시 읽는다(기다리는 동안 산 강화는 다음 차례부터).
    private async UniTaskVoid DeliverAsync(CancellationToken _token)
    {
        while (true)
        {
            float _seconds = Mathf.Max(MIN_SECONDS, _stats.Evaluate(StatType.WarpCooldown, _settings.WarpCooldownSeconds));
            _nextAt.Value = NetworkManager.ServerTime.Time + _seconds;
            if (await UniTask.Delay(TimeSpan.FromSeconds(_seconds), DelayType.UnscaledDeltaTime, cancellationToken: _token).SuppressCancellationThrow())
            {
                return;
            }

            Deliver();
        }
    }

    private void Deliver()
    {
        // 분쇄기가 받을 수 있는 만큼만 꺼낸다. 넘치는 목재는 가방에 남는다.
        int _amount = Mathf.Min(WarpAmount.Of(_backpack.Count.Value, _backpack.Capacity.Value, _stats.Evaluate(StatType.WarpShare, 0f)), _grindZone.ServerFreeSpace);
        if (_amount <= 0)
        {
            return;
        }

        if (_grindZone.ServerAdd(_backpack.ServerTake(_amount)) > 0)
        {
            _effects.PlayWarp(transform.position, _grindZone.DropPoint);
        }
    }

    private void StopDelivering()
    {
        _deliverCts?.Cancel();
        _deliverCts?.Dispose();
        _deliverCts = null;
    }
}
