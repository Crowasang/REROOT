using System.Collections.Generic;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 가운데 분쇄기(씬 NetworkBehaviour). 범위 안에서 E를 누르고 있는 플레이어의 가방 목재를 서버가 갈아 팀 돈(협동 팀 지갑 IWallet.Wood)으로 바꾼다.
// 갈기 속도와 목재당 돈은 팀 강화(IStatService의 GrindSpeed·MoneyPerWood)를 따른다.
// 범위는 SphereCollider 트리거다. 서버는 들어온 플레이어를 모으고, 내 화면은 내 플레이어가 들어 있는지만 HUD 안내용으로 알린다.
// 누군가 갈고 있는 동안(_isGrinding)은 모든 화면의 연출(GrinderEffectView)이 본다.
[RequireComponent(typeof(SphereCollider))]
public class GrinderMachine : NetworkBehaviour, IGrindZone
{
    private readonly NetworkVariable<bool> _isGrinding = new();
    private readonly ReactiveProperty<bool> _isGrindingView = new(false);
    private readonly ReactiveProperty<bool> _isLocalPlayerInRange = new(false);
    private readonly List<CoopPlayer> _playersInRange = new();
    private readonly Dictionary<CoopPlayer, Grinder> _grinders = new();
    private readonly List<CoopPlayer> _staleBuffer = new();

    private CoopSettings _settings;
    private IWallet _wallet;
    private IStatService _stats;
    private NetworkTickSystem _tickSystem;

    /// <summary>모든 화면용. 누군가 지금 목재를 갈고 있으면 true(연출용)</summary>
    public ReadOnlyReactiveProperty<bool> IsGrindingView => _isGrindingView;

    public ReadOnlyReactiveProperty<bool> IsLocalPlayerInRange => _isLocalPlayerInRange;

    [Inject]
    public void Construct(CoopSettings _settings, IWallet _wallet, IStatService _stats, ILocalPlayer _localPlayer)
    {
        this._settings = _settings;
        this._wallet = _wallet;
        this._stats = _stats;
        GetComponent<SphereCollider>().radius = _settings.GrindRange;

        // 내 플레이어가 사라지면(나감, 연결 끊김) 트리거 나가기 이벤트가 안 올 수 있으므로 안내를 직접 끈다.
        _localPlayer.Player.Where(_player => _player == null).Subscribe(_ => _isLocalPlayerInRange.Value = false).AddTo(this);
    }

    public override void OnNetworkSpawn()
    {
        _isGrinding.OnValueChanged += HandleGrindingChanged;
        _isGrindingView.Value = _isGrinding.Value;

        if (IsServer)
        {
            _tickSystem = NetworkManager.NetworkTickSystem;
            _tickSystem.Tick += HandleTick;
        }
    }

    public override void OnNetworkDespawn()
    {
        _isGrinding.OnValueChanged -= HandleGrindingChanged;
        if (_tickSystem != null)
        {
            _tickSystem.Tick -= HandleTick;
            _tickSystem = null;
        }

        _playersInRange.Clear();
        _grinders.Clear();
        _isLocalPlayerInRange.Value = false;
        // 나가거나 종료할 때 갈던 중이었어도 로비 화면의 연출은 멈춘다.
        _isGrindingView.Value = false;
    }

    public override void OnDestroy()
    {
        _isGrindingView.Dispose();
        _isLocalPlayerInRange.Dispose();
        base.OnDestroy();
    }

    private void OnTriggerEnter(Collider _other)
    {
        CoopPlayer _player = _other.GetComponentInParent<CoopPlayer>();
        if (_player == null)
        {
            return;
        }

        if (IsServer && !_playersInRange.Contains(_player))
        {
            _playersInRange.Add(_player);
        }

        if (_player.IsSpawned && _player.IsOwner)
        {
            _isLocalPlayerInRange.Value = true;
        }
    }

    private void OnTriggerExit(Collider _other)
    {
        CoopPlayer _player = _other.GetComponentInParent<CoopPlayer>();
        if (_player == null)
        {
            return;
        }

        if (IsServer)
        {
            RemovePlayer(_player);
        }

        if (_player.IsOwner)
        {
            _isLocalPlayerInRange.Value = false;
        }
    }

    // 서버 틱마다 범위 안에서 E를 누르고 있는 사람의 목재를 갈아 팀 돈에 더한다.
    private void HandleTick()
    {
        float _delta = 1f / _tickSystem.TickRate;
        bool _anyGrinding = false;
        float _woodPerSecond = _stats.Evaluate(StatType.GrindSpeed, _settings.GrindWoodPerSecond);
        int _moneyPerWood = Mathf.Max(0, Mathf.RoundToInt(_stats.Evaluate(StatType.MoneyPerWood, _settings.MoneyPerWood)));

        // 나간·풀로 돌아간 플레이어는 트리거 나가기가 안 올 수 있어 여기서 정리한다.
        _staleBuffer.Clear();
        foreach (CoopPlayer _player in _playersInRange)
        {
            if (_player == null || !_player.IsSpawned || !_player.gameObject.activeInHierarchy)
            {
                _staleBuffer.Add(_player);
            }
        }

        foreach (CoopPlayer _player in _staleBuffer)
        {
            RemovePlayer(_player);
        }

        foreach (CoopPlayer _player in _playersInRange)
        {
            if (!_grinders.TryGetValue(_player, out Grinder _grinder))
            {
                _grinder = new Grinder(_woodPerSecond);
                _grinders.Add(_player, _grinder);
            }

            _grinder.SetWoodPerSecond(_woodPerSecond);

            int _available = _player.Backpack.Count.Value;
            if (!_player.ServerWantsGrind || _available <= 0)
            {
                _grinder.Stop();
                continue;
            }

            _anyGrinding = true;
            int _amount = _grinder.Tick(_delta, _available);
            if (_amount <= 0)
            {
                continue;
            }

            int _taken = _player.Backpack.ServerTake(_amount);
            if (_taken > 0)
            {
                _wallet.AddWood(_taken * _moneyPerWood);
            }
        }

        _isGrinding.Value = _anyGrinding;
    }

    private void RemovePlayer(CoopPlayer _player)
    {
        _playersInRange.Remove(_player);
        if (_player != null && _grinders.TryGetValue(_player, out Grinder _grinder))
        {
            _grinder.Stop();
        }

        _grinders.Remove(_player);
    }

    private void HandleGrindingChanged(bool _previous, bool _current)
    {
        _isGrindingView.Value = _current;
    }
}
