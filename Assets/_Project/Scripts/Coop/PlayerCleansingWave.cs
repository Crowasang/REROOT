using System;
using System.Collections.Generic;
using R3;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

// 정화의 물결(R). 마지막 골드 강화로 열리면, 누른 자리에서 초록 고리가 퍼지며 지나간 나무를 모두 쓰러뜨린다(유물은 보통 한 대).
// 판정은 서버만 한다. 네트워크 틱마다 고리 안에 든 나무를 상한만큼만 쳐서(CleansingWaveQueue) 한 프레임에 몰리지 않게 한다.
// 풀에서 다시 꺼내 쓰므로 입력은 CoopPlayer가 스폰마다 Bind/Unbind 한다.
[RequireComponent(typeof(CoopPlayer))]
public class PlayerCleansingWave : NetworkBehaviour, ICooldownSkill
{
    private readonly NetworkVariable<bool> _isUnlocked = new();
    private readonly NetworkVariable<double> _readyAt = new();
    private readonly ReactiveProperty<bool> _isUnlockedView = new(false);
    private readonly ReactiveProperty<double> _readyAtView = new(0d);
    private readonly Cooldown _cooldown = new();
    private readonly CleansingWaveQueue _queue = new();
    private readonly List<int> _trees = new();

    private CoopPlayer _player;
    private IStatService _stats;
    private IForest _forest;
    private ICoopRun _run;
    private ServerHitDealer _hitDealer;
    private SkillEffects _effects;
    private PlayerStatsData _data;
    private CoopSettings _coopSettings;
    private CleansingWaveSettings _settings;
    private IDisposable _statsSubscription;
    private InputAction _waveAction;
    // 틱을 받는 중이면 그 틱 시스템. 접속이 닫히며 NetworkManager가 먼저 비어도 해제할 수 있게 들고 있는다.
    private NetworkTickSystem _tickSystem;
    private double _startedAt;

    public ReadOnlyReactiveProperty<bool> IsUnlockedView => _isUnlockedView;
    public ReadOnlyReactiveProperty<double> ReadyAtView => _readyAtView;

    private void Awake()
    {
        _player = GetComponent<CoopPlayer>();
    }

    [Inject]
    public void Construct(IStatService _stats, IForest _forest, ICoopRun _run, ServerHitDealer _hitDealer, SkillEffects _effects,
        PlayerStatsData _data, CoopSettings _coopSettings, CleansingWaveSettings _settings)
    {
        this._stats = _stats;
        this._forest = _forest;
        this._run = _run;
        this._hitDealer = _hitDealer;
        this._effects = _effects;
        this._data = _data;
        this._coopSettings = _coopSettings;
        this._settings = _settings;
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
        StopWave();
        Unbind();
    }

    public override void OnDestroy()
    {
        Unbind();
        StopWave();
        _statsSubscription?.Dispose();
        _isUnlockedView.Dispose();
        _readyAtView.Dispose();
        base.OnDestroy();
    }

    /// <summary>내 플레이어일 때 CleansingWave 액션을 받기 시작한다.</summary>
    public void Bind(InputAction _waveAction)
    {
        Unbind();
        this._waveAction = _waveAction;
        _waveAction.performed += HandleWave;
    }

    public void Unbind()
    {
        if (_waveAction == null)
        {
            return;
        }

        _waveAction.performed -= HandleWave;
        _waveAction = null;
    }

    // 커서가 잠겨 있을 때(메뉴가 닫혀 있을 때)만 보낸다. 쓸 수 있는지는 서버가 다시 검사한다.
    private void HandleWave(InputAction.CallbackContext _context)
    {
        if (Cursor.lockState == CursorLockMode.Locked && _isUnlocked.Value)
        {
            WaveServerRpc();
        }
    }

    [Rpc(SendTo.Server)]
    private void WaveServerRpc(RpcParams _rpcParams = default)
    {
        double _now = NetworkManager.ServerTime.Time;
        if (_rpcParams.Receive.SenderClientId != OwnerClientId
            || !CleansingWaveRules.CanCast(_isUnlocked.Value, _cooldown.IsReady(_now), _run.State.CurrentValue, _player.IsInPlainZone))
        {
            return;
        }

        Vector3 _center = transform.position;
        _forest.QueryStanding(_center, _settings.Radius, _trees);
        _queue.Begin(_center, _trees, _index => _forest.PlacementOf(_index).Position);
        _startedAt = _now;
        _cooldown.Start(_now, _settings.CooldownSeconds);
        _readyAt.Value = _now + _cooldown.Remaining(_now);
        _effects.PlayCleansingWave(_center);
        if (_tickSystem == null)
        {
            _tickSystem = NetworkManager.NetworkTickSystem;
            _tickSystem.Tick += HandleTick;
        }
    }

    // 서버 전용. 고리 안에 든 나무를 친다. 그사이 남이 먼저 쓰러뜨린 나무는 건너뛴다.
    private void HandleTick()
    {
        float _elapsed = (float)(NetworkManager.ServerTime.Time - _startedAt);
        _queue.Take(_elapsed, _settings.Radius, _settings.ExpandSeconds, _settings.MaxFellsPerTick, _trees);
        foreach (int _index in _trees)
        {
            if (_forest.IsStanding(_index))
            {
                _hitDealer.DealTree(OwnerClientId, _index, DamageFor(_index), 0f, 1f, true);
            }
        }

        if (_queue.IsDone)
        {
            StopWave();
        }
    }

    private int DamageFor(int _index)
    {
        if (!_forest.IsRelic(_index))
        {
            return _forest.MaxHpOf(_index);
        }

        int _hit = CleansingWaveRules.RelicDamage(_stats.Evaluate(StatType.AttackDamage, _data.Damage));
        return PlayerCountScaling.ScaleDamage(_hit, NetworkManager.ConnectedClientsIds.Count, _coopSettings.HpPerExtraPlayer);
    }

    private void StopWave()
    {
        _queue.Clear();
        if (_tickSystem != null)
        {
            _tickSystem.Tick -= HandleTick;
            _tickSystem = null;
        }
    }

    private void WriteUnlocked()
    {
        _isUnlocked.Value = CleansingWaveRules.IsUnlocked(_stats.Evaluate(StatType.CleansingWave, 0f));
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
