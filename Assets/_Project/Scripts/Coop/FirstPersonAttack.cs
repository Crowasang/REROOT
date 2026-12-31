using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

// 1인칭 베기. 내 플레이어는 Attack을 누르고 있는 동안(설정에 따라 한 번 눌러 켜 둔 동안) 공격 속도에 맞춰 휘두르고, 맞는 순간 눈 위치와 바라보는 방향을 서버에 보낸다.
// 판정과 피해는 서버만 한다: 눈 앞 범위의 대상을 모아 ServerHitDealer로 때리고(크게 베기가 뜨면 더 넓게), 이어서 스킬(ISwingSkill)들을 부른다.
// 휘두르는 모습(1인칭 팔, 다른 사람에게 보이는 몸)은 OnSwing을 받는 CoopPlayerAnimator가 그린다.
// 풀에서 다시 꺼내 쓰므로 입력은 CoopPlayer가 스폰마다 Bind/Unbind 한다.
public class FirstPersonAttack : NetworkBehaviour
{
    [Tooltip("카메라가 붙은 눈. 이 위치와 정면 방향으로 판정한다.")]
    [SerializeField] private Transform _eye;

    [Header("타이밍")]
    [Tooltip("한 번 휘두르는 시간 중 실제로 맞는 지점(0~1). 베기 클립(Clip_Chop)의 타격 프레임과 같은 50%다.")]
    [SerializeField, Range(0f, 1f)] private float _hitTiming = 0.5f;

    private readonly List<IDamageable> _targets = new();
    private readonly List<int> _treeTargets = new();
    private readonly DamageableQuery _query = new();
    private readonly HitRateLimiter _rateLimiter = new();
    private readonly Subject<Unit> _onSwing = new();
    private readonly Subject<Unit> _onStrike = new();
    private readonly Subject<Unit> _onBagFull = new();
    private readonly List<int> _reachBuffer = new();
    private readonly ChopInput _chopInput = new();

    /// <summary>내 플레이어가 한 번 휘두르기 시작할 때(맞는 순간은 그 뒤 _hitTiming 지점).</summary>
    public Observable<Unit> OnSwing => _onSwing;

    /// <summary>내 도끼가 닿는 순간(서버에 타격을 보내기 바로 앞). 맞은 결과는 뒤이어 IForest.OnTreeHit으로 온다.</summary>
    public Observable<Unit> OnStrike => _onStrike;

    /// <summary>내 화면용. 가방이 가득 찬 채 유물 나무가 닿지 않는 곳을 휘둘렀다(HUD가 안내를 띄운다).</summary>
    public Observable<Unit> OnBagFull => _onBagFull;

    private readonly List<Vector3> _felledPositions = new();

    private CoopPlayer _player;
    private PlayerBackpack _backpack;
    private ServerHitDealer _hitDealer;
    private WorldTreeSync _worldTree;
    private IForest _forest;
    private IReadOnlyList<ISwingSkill> _skills;
    private IStatService _stats;
    private PlayerStatsData _data;
    private CoopSettings _settings;
    private ISettingsService _playerSettings;

    private InputAction _attackAction;
    private CancellationTokenSource _cts;
    private bool _isHolding;

    private void Awake()
    {
        _player = GetComponentInParent<CoopPlayer>();
        _backpack = GetComponentInParent<PlayerBackpack>();
    }

    // 풀에서 다시 꺼내 쓰므로 스폰마다 서버의 타격 간격 기록을 지운다.
    public override void OnNetworkSpawn()
    {
        _rateLimiter.Reset();
    }

    [Inject]
    public void Construct(ServerHitDealer _hitDealer, IForest _forest, IReadOnlyList<ISwingSkill> _skills, IStatService _stats, PlayerStatsData _data, CoopSettings _settings, WorldTreeSync _worldTree, ISettingsService _playerSettings)
    {
        this._hitDealer = _hitDealer;
        this._worldTree = _worldTree;
        this._forest = _forest;
        this._skills = _skills;
        this._stats = _stats;
        this._data = _data;
        this._settings = _settings;
        this._playerSettings = _playerSettings;
    }

    /// <summary>내 플레이어일 때 Attack 액션을 받기 시작한다. 디스폰되면 Unbind로 진행 중인 휘두르기까지 멈춘다.</summary>
    public void Bind(InputAction _attackAction)
    {
        Unbind();
        _cts = new CancellationTokenSource();
        this._attackAction = _attackAction;
        _attackAction.performed += HandleAttack;
    }

    public void Unbind()
    {
        if (_attackAction != null)
        {
            _attackAction.performed -= HandleAttack;
            _attackAction = null;
        }

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    public override void OnDestroy()
    {
        Unbind();
        _onSwing.Dispose();
        _onStrike.Dispose();
        _onBagFull.Dispose();
        base.OnDestroy();
    }

    // 커서가 잠겨 있을 때 누른 것만 휘두른다. 커서를 다시 잠그는 클릭(CoopCursorLock, 버튼을 뗄 때 잠근다)은 여기서 걸러진다.
    private void HandleAttack(InputAction.CallbackContext _context)
    {
        if (_cts == null || Cursor.lockState != CursorLockMode.Locked)
        {
            return;
        }

        _chopInput.Press(_playerSettings.IsChopToggle.CurrentValue);
        if (!_isHolding)
        {
            HoldAttackAsync(_cts.Token).Forget();
        }
    }

    // 누르고 있는 동안(또는 켜 둔 동안) 계속 휘두른다. ESC로 커서가 풀리면 지금 휘두르기까지만 하고 멈춘다.
    private async UniTaskVoid HoldAttackAsync(CancellationToken _token)
    {
        _isHolding = true;
        try
        {
            while (_attackAction != null && _chopInput.IsSwinging(_playerSettings.IsChopToggle.CurrentValue, _attackAction.IsPressed()) && Cursor.lockState == CursorLockMode.Locked)
            {
                await SwingAsync(_token);
            }
        }
        finally
        {
            _isHolding = false;
            _chopInput.Stop();
        }
    }

    // 가방이 가득 차면 휘두르기는 하되 서버가 유물 나무(씨앗)만 친다(숲 나무는 대미지 없음). 화면 가운데 안내는 CoopHudPresenter가 띄운다.
    private bool IsBagFull()
    {
        return _backpack != null && _backpack.IsFull;
    }

    // 눈 앞 공격 구의 중심. 서버 판정과 내 화면의 안내가 같은 자리를 쓴다.
    private Vector3 AttackPoint(Vector3 _eyePosition, Vector3 _direction)
    {
        return _eyePosition + _direction * _stats.Evaluate(StatType.AttackReach, _data.AttackReach);
    }

    private float AttackRadius()
    {
        return _stats.Evaluate(StatType.AttackRadius, _data.AttackRadius);
    }

    // 가방이 가득 차 이번 휘두르기가 아무것도 못 벨 때만 알린다. 유물 나무가 닿으면 벨 수 있으니 알리지 않는다.
    private void NotifyIfBagFull()
    {
        if (_player.IsInPlainZone || !IsBagFull())
        {
            return;
        }

        _forest.QueryHittable(AttackPoint(_eye.position, _eye.forward), AttackRadius(), _reachBuffer);
        if (!FullBagTargets.KeepRelics(_forest, _reachBuffer))
        {
            _onBagFull.OnNext(Unit.Default);
        }
    }

    private async UniTask SwingAsync(CancellationToken _token)
    {
        // 한 번 휘두르는 시간을 호스트가 정해 준 공격 속도에서 구하고, 그 안에서 맞는 시점과 남은 시간을 나눈다(PlayerAttack과 같은 규칙).
        float _swingDuration = 1f / Mathf.Max(0.1f, _player.AttacksPerSecond);
        float _hitDelay = _swingDuration * _hitTiming;
        float _cooldown = _swingDuration - _hitDelay;
        _onSwing.OnNext(Unit.Default);
        NotifyIfBagFull();

        await UniTask.Delay(TimeSpan.FromSeconds(_hitDelay), cancellationToken: _token);
        _onStrike.OnNext(Unit.Default);
        HitServerRpc(_eye.position, _eye.forward);

        if (_cooldown > 0f)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(_cooldown), cancellationToken: _token);
        }
    }

    // 서버에서 실행된다. 보낸 사람이 이 플레이어의 주인인지, 눈 위치가 몸 근처인지 확인한 뒤 판정한다.
    [Rpc(SendTo.Server)]
    private void HitServerRpc(Vector3 _eyePosition, Vector3 _forward, RpcParams _rpcParams = default)
    {
        if (_rpcParams.Receive.SenderClientId != OwnerClientId)
        {
            return;
        }

        // 조작된 NaN·무한대 값은 거리·방향 검사를 통과할 수 있으므로 먼저 거른다.
        if (!float.IsFinite(_eyePosition.x) || !float.IsFinite(_eyePosition.y) || !float.IsFinite(_eyePosition.z)
            || !float.IsFinite(_forward.x) || !float.IsFinite(_forward.y) || !float.IsFinite(_forward.z))
        {
            return;
        }

        if (!EyeCheck.IsNearBody(_eyePosition, transform.position, _settings.MaxEyeDistance, _player.MoveSpeed, _settings.EyeLagSeconds)
            || _forward.sqrMagnitude < 1e-6f)
        {
            return;
        }

        // 호스트가 정한 공격 속도보다 빨리 오는 타격은 버린다(조작된 클라이언트가 RPC를 연타하는 것을 막는다).
        if (!_rateLimiter.TryAccept(Time.realtimeSinceStartupAsDouble, _player.AttacksPerSecond, _settings.HitRateTolerance))
        {
            return;
        }

        // 세계수 구역 안: 강화·스킬 없이 기본 사거리·범위로 세계수만 친다(숲 나무·다른 대상·스킬은 건너뛴다).
        if (_player.IsInPlainZone)
        {
            if (_worldTree != null)
            {
                Vector3 _direction = _forward.normalized;
                _worldTree.ServerHit(OwnerClientId, _eyePosition + _direction * _data.AttackReach, _direction, _data.AttackRadius);
            }

            return;
        }

        // 길이를 1로 맞춰 방향 벡터로 사거리를 늘리지 못하게 한다.
        Vector3 _attackPoint = AttackPoint(_eyePosition, _forward.normalized);
        float _critChance = Mathf.Clamp01(_stats.Evaluate(StatType.CritChance, _data.CritChance));
        float _critMultiplier = Mathf.Max(1f, _stats.Evaluate(StatType.CritMultiplier, _data.CritMultiplier));

        // 크게 베기: 휘두르기마다 한 번 굴린다. 뜨면 범위가 넓어지고, 맞은 대상은 모두 치명타다(유물처럼 단단한 나무용).
        bool _isBig = CriticalHit.IsCritical(_critChance, UnityEngine.Random.value);
        float _swingCrit = _isBig ? 1f : 0f;
        float _attackRadius = BigSwing.Radius(AttackRadius(), _critMultiplier, _isBig);
        _forest.QueryHittable(_attackPoint, _attackRadius, _treeTargets);

        // 가방이 가득 차면 유물 나무만 친다. 숲 나무·다른 대상·스킬은 비울 때까지 쉰다.
        bool _isBagFull = IsBagFull();
        if (_isBagFull)
        {
            FullBagTargets.KeepRelics(_forest, _treeTargets);
        }
        else
        {
            _query.Collect(_attackPoint, _attackRadius, _targets);
        }

        int _baseDamage = Mathf.Max(1, Mathf.RoundToInt(_stats.Evaluate(StatType.AttackDamage, _data.Damage)));
        int _damage = PlayerCountScaling.ScaleDamage(_baseDamage, NetworkManager.ConnectedClientsIds.Count, _settings.HpPerExtraPlayer);

        _felledPositions.Clear();
        foreach (int _index in _treeTargets)
        {
            DamageHit _hit = _hitDealer.DealTree(OwnerClientId, _index, _damage, _swingCrit, _critMultiplier);
            if (_hit.IsFelled)
            {
                _felledPositions.Add(_hit.Position);
            }
        }

        _treeTargets.Clear();

        // 나무가 아닌 대상(바위·상자 등): 맞아서 사라져도 목록이 흔들리지 않게 미리 모아 둔 뒤 때린다.
        foreach (IDamageable _target in _targets)
        {
            DamageHit _hit = _hitDealer.Deal(_target, _damage, _swingCrit, _critMultiplier, _attackPoint);
            if (_hit.IsFelled)
            {
                _felledPositions.Add(_hit.Position);
            }
        }

        _targets.Clear();
        if (_isBagFull)
        {
            return;
        }

        SwingContext _context = new(OwnerClientId, _eyePosition, _forward.normalized, _attackPoint, _damage, _critChance, _critMultiplier, _felledPositions);
        for (int i = 0; i < _skills.Count; i++)
        {
            _skills[i].ServerOnSwing(_context);
        }
    }
}
