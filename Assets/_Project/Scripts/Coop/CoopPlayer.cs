using System;
using R3;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using VContainer;

// 협동 플레이어 프리팹의 루트. 내 플레이어(IsOwner)일 때만 입력·카메라·AudioListener·1인칭 도끼를 켠다.
// 다른 사람의 플레이어는 NetworkTransform이 움직이므로 Rigidbody를 키네마틱으로 두고 몸 모델만 보인다.
// 풀에서 다시 꺼내 쓰므로 스폰할 때마다 켜고 끌 것을 모두 다시 정한다.
[RequireComponent(typeof(Rigidbody))]
public class CoopPlayer : NetworkBehaviour
{
    [Header("내 플레이어만")]
    [SerializeField] private Camera _camera;
    [SerializeField] private AudioListener _audioListener;
    [Tooltip("카메라 앞에 보이는 1인칭 도끼")]
    [SerializeField] private GameObject _viewModel;

    [Header("다른 사람에게 보이는 몸")]
    [Tooltip("내 플레이어일 때는 그림자만 남긴다(카메라가 몸 안에 있으므로).")]
    [SerializeField] private Renderer[] _bodyRenderers;

    [Header("부품")]
    [SerializeField] private FirstPersonLook _look;
    [SerializeField] private FirstPersonMovement _movement;
    [Tooltip("Attack을 누르는 동안 휘두르고 서버에 타격을 보낸다.")]
    [SerializeField] private FirstPersonAttack _attack;
    [Tooltip("정화의 물결(R). 마지막 골드 강화로 열린다.")]
    [SerializeField] private PlayerCleansingWave _cleansingWave;
    [Tooltip("길을 여는 도끼(우클릭). 씨앗 강화로 열린다.")]
    [SerializeField] private PlayerGiantAxe _giantAxe;
    [Tooltip("루트 위치를 보내는 NetworkTransform(소유자 권한). 처음 자리로 순간이동할 때 쓴다.")]
    [SerializeField] private NetworkTransform _networkTransform;

    private LocalPlayerRegistry _registry;
    private PlayerBackpack _backpack;
    private PlayerWarp _warp;
    private ICoopSpawnPoint _spawnPoint;
    private PlayerInputAction _input;
    private IKeyBindings _keys;
    private Rigidbody _rb;
    private IStatService _stats;
    private PlayerStatsData _statsData;
    private IDisposable _statsSubscription;
    private CoopPlayerAnimator _bodyAnimation;
    // 엔딩 연출 중(주인만): 조작을 풀고 몸을 보이며, 숲은 연출 카메라 기준으로 그린다.
    private bool _isCinematic;
    private Camera _viewOverride;

    // 호스트가 자기 강화(IStatService)로 계산해 쓰는 값. 강화는 팀 공용이라 참가자는 읽기만 한다.
    private readonly NetworkVariable<float> _attacksPerSecond = new();
    private readonly NetworkVariable<float> _moveSpeed = new();
    // 세계수 구역 안(서버가 정함): 강화 없이 기본 공격 속도·이동 속도, 스킬 없음
    private readonly NetworkVariable<bool> _isInPlainZone = new();

    /// <summary>호스트가 정한 공격 속도(초당 휘두르는 횟수). 휘두르는 간격과 서버의 타격 간격 검사에 쓴다.</summary>
    public float AttacksPerSecond => _attacksPerSecond.Value;

    /// <summary>호스트가 정한 이동 속도</summary>
    public float MoveSpeed => _moveSpeed.Value;
    public bool IsInPlainZone => _isInPlainZone.Value;

    /// <summary>이 플레이어의 가방(HUD·분쇄기가 읽는다)</summary>
    public PlayerBackpack Backpack => _backpack;

    /// <summary>목재 회수(저절로). HUD의 가방 밑 막대가 읽는다.</summary>
    public ICooldownSkill Warp => _warp;

    public FirstPersonAttack Attack => _attack;
    public FirstPersonMovement Movement => _movement;
    public FirstPersonLook Look => _look;

    /// <summary>이 플레이어의 정화의 물결(HUD가 남은 초를 읽는다)</summary>
    public PlayerCleansingWave CleansingWave => _cleansingWave;

    /// <summary>이 플레이어의 길을 여는 도끼(HUD가 남은 초를 읽는다)</summary>
    public PlayerGiantAxe GiantAxe => _giantAxe;

    // 내 플레이어의 시점 카메라(인스턴싱 숲의 시야 판정에 쓴다). 엔딩 연출 중에는 연출 카메라.
    public Camera Camera => _viewOverride != null ? _viewOverride : _camera;

    /// <summary>몸 애니메이션(엔딩에서 심는 동작, 씨앗을 쥘 오른손, 도끼 내려놓기)</summary>
    public CoopPlayerAnimator BodyAnimation => _bodyAnimation;

    public bool IsCinematic => _isCinematic;

    /// <summary>서버 전용. 분쇄기 넣기 요청(E로 켠다). 서버가 RPC로 받아 둔다.</summary>
    public FeedRequest ServerFeed { get; } = new();

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _backpack = GetComponent<PlayerBackpack>();
        _warp = GetComponent<PlayerWarp>();
        _bodyAnimation = GetComponent<CoopPlayerAnimator>();
    }

    [Inject]
    public void Construct(LocalPlayerRegistry _registry, ICoopSpawnPoint _spawnPoint, IStatService _stats, PlayerStatsData _statsData, IKeyBindings _keys)
    {
        this._keys = _keys;
        this._stats = _stats;
        this._statsData = _statsData;
        this._registry = _registry;
        this._spawnPoint = _spawnPoint;
    }

    public override void OnNetworkSpawn()
    {
        ServerFeed.Cancel();
        _isCinematic = false;
        _viewOverride = null;
        // 서버가 먼저 값을 정한다(참가자는 스폰 전에 이미 받아 둔다). 강화가 바뀌면 다시 정한다.
        if (IsServer)
        {
            WriteStats();
            _statsSubscription?.Dispose();
            _statsSubscription = _stats.OnChanged.Subscribe(_ => WriteStats());
        }

        bool _isMine = IsOwner;
        _camera.enabled = _isMine;
        _audioListener.enabled = _isMine;
        _viewModel.SetActive(_isMine);
        // 내 몸은 카메라가 안에 있으므로 그림자만 남긴다.
        ShowBody(!_isMine);

        // 내 플레이어는 물리로 걷고(보간으로 카메라가 부드럽게), 다른 사람은 NetworkTransform이 옮긴다.
        _rb.isKinematic = !_isMine;
        _rb.interpolation = _isMine ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;

        if (!_isMine)
        {
            return;
        }

        if (_input == null)
        {
            _input = new PlayerInputAction();
            // 설정에서 키를 바꾸면 게임 중에도 바로 바뀐다.
            _keys.Version.Subscribe(_ => ApplyKeys()).AddTo(this);
        }

        BindInput(0f);
        _registry.Set(this);
    }

    // Move는 0번이 묶음(2D Vector)이고 1~4번이 위·아래·왼쪽·오른쪽이다.
    private void ApplyKeys()
    {
        PlayerInputAction.PlayerActions _actions = _input.Player;
        _actions.Move.ApplyBindingOverride(1, _keys.PathOf(KeyAction.Forward));
        _actions.Move.ApplyBindingOverride(2, _keys.PathOf(KeyAction.Back));
        _actions.Move.ApplyBindingOverride(3, _keys.PathOf(KeyAction.Left));
        _actions.Move.ApplyBindingOverride(4, _keys.PathOf(KeyAction.Right));
        _actions.Jump.ApplyBindingOverride(0, _keys.PathOf(KeyAction.Jump));
        _actions.Attack.ApplyBindingOverride(0, _keys.PathOf(KeyAction.Chop));
        _actions.Interact.ApplyBindingOverride(0, _keys.PathOf(KeyAction.Interact));
        _actions.GiantAxe.ApplyBindingOverride(0, _keys.PathOf(KeyAction.GiantAxe));
        _actions.CleansingWave.ApplyBindingOverride(0, _keys.PathOf(KeyAction.CleansingWave));
    }

    private void BindInput(float _startYaw)
    {
        _look.Bind(_input.Player.Look, _startYaw);
        _movement.Bind(_input.Player.Move, _input.Player.Jump, () => _moveSpeed.Value, _statsData);
        _attack.Bind(_input.Player.Attack);
        _cleansingWave.Bind(_input.Player.CleansingWave);
        _giantAxe.Bind(_input.Player.GiantAxe);
        _input.Player.Interact.performed += HandleInteractPressed;
        _input.Player.Enable();
    }

    private void UnbindInput()
    {
        if (_input != null)
        {
            _input.Player.Interact.performed -= HandleInteractPressed;
            _input.Player.Disable();
        }

        _look.Unbind();
        _movement.Unbind();
        _attack.Unbind();
        _cleansingWave.Unbind();
        _giantAxe.Unbind();
    }

    private void ShowBody(bool _isVisible)
    {
        foreach (Renderer _renderer in _bodyRenderers)
        {
            // 겉모습 에셋(Art/Varco, 깃에 없음)이 빠지면 칸이 비어 있을 수 있다. 여기서 멈추면 입력이 안 켜지므로 건너뛴다.
            if (_renderer == null)
            {
                continue;
            }

            _renderer.shadowCastingMode = _isVisible ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
            // 몸 도끼 소켓이면 상위 단계 도끼(목록에 없는 모델)도 같이 맞춘다.
            AxeSkinView _axe = _renderer.GetComponentInParent<AxeSkinView>(true);
            if (_axe != null)
            {
                _axe.SetShadowMode(_renderer.shadowCastingMode);
            }
        }
    }

    /// <summary>1인칭 카메라의 위아래 시야각(도). 설정에서 바꾼다.</summary>
    public void SetFieldOfView(float _degrees)
    {
        _camera.fieldOfView = _degrees;
    }

    /// <summary>주인만. 엔딩 연출을 시작한다: 조작을 풀고(이동·시점·도끼·넣기), 1인칭 카메라·팔을 끄고, 내 몸을 보이며,
    /// 물리를 멈춘다. 화면은 _view(연출 카메라)가 그리고, 숲도 그 카메라 기준으로 그린다.</summary>
    public void EnterCinematic(Camera _view)
    {
        if (!IsOwner || _isCinematic)
        {
            return;
        }

        _isCinematic = true;
        _viewOverride = _view;
        ServerFeed.Cancel();
        UnbindInput();
        _camera.enabled = false;
        _viewModel.SetActive(false);
        ShowBody(true);
        _rb.linearVelocity = Vector3.zero;
        _rb.isKinematic = true;
        _rb.interpolation = RigidbodyInterpolation.None;
        // 뛰던 중이면 물리가 멈춰 공중에 떠 있게 되므로 땅에 내려놓는다.
        transform.position = _movement.GroundPoint();
    }

    /// <summary>주인만. 연출을 끝내고 조작·1인칭 시점으로 돌아간다. 바라보던 방향은 지킨다.</summary>
    public void ExitCinematic()
    {
        if (!IsOwner || !_isCinematic)
        {
            return;
        }

        _isCinematic = false;
        _viewOverride = null;
        _rb.isKinematic = false;
        _rb.interpolation = RigidbodyInterpolation.Interpolate;
        _camera.enabled = true;
        _viewModel.SetActive(true);
        ShowBody(false);
        BindInput(_look.Yaw);
    }

    /// <summary>주인만, 연출 중. 순간이동해 _lookAt 쪽을 본다(암전 중 자리 잡기).</summary>
    public void CinematicPlace(Vector3 _position, Vector3 _lookAt)
    {
        if (!_isCinematic)
        {
            return;
        }

        Teleport(_position);
        Face(_position, _lookAt);
    }

    /// <summary>주인만, 연출 중. 매 프레임 조금씩 옮긴다(걷기). 순간이동이 아니라 다른 화면에서도 부드럽게 보이고,
    /// 몸 애니메이션이 위치 변화로 걷기를 튼다.</summary>
    public void CinematicMove(Vector3 _position, Vector3 _lookAt)
    {
        if (!_isCinematic)
        {
            return;
        }

        transform.position = _position;
        Face(_position, _lookAt);
    }

    private void Face(Vector3 _from, Vector3 _lookAt)
    {
        Vector3 _direction = _lookAt - _from;
        _direction.y = 0f;
        if (_direction.sqrMagnitude < 0.0001f)
        {
            return;
        }

        _look.SetYaw(Quaternion.LookRotation(_direction).eulerAngles.y);
    }

    // NetworkTransform이 스폰을 마친 뒤에 처음 자리로 옮긴다(소유자 권한이라 내 쪽에서 보낸다).
    protected override void OnNetworkPostSpawn()
    {
        if (!IsOwner)
        {
            return;
        }

        TeleportToSpawn();
    }

    /// <summary>서버가 부른다. 이 플레이어의 주인 컴퓨터에서 시작 자리로 순간이동한다(다음 판 시작).</summary>
    [Rpc(SendTo.Owner)]
    public void ReturnToSpawnRpc()
    {
        TeleportToSpawn();
    }

    /// <summary>서버가 부른다. 이 플레이어의 주인 컴퓨터에서 정한 자리로 순간이동한다(개발용 세계수 앞 이동, 엔딩 연출).</summary>
    [Rpc(SendTo.Owner)]
    public void TeleportRpc(Vector3 _position)
    {
        Teleport(_position);
    }

    // 소유자 권한 NetworkTransform이라 주인 쪽에서 옮겨야 모두에게 퍼진다.
    private void TeleportToSpawn()
    {
        Vector3 _start = _spawnPoint.PositionFor(OwnerClientId);
        Teleport(_start);
    }

    // 소유자 권한 NetworkTransform이라 주인 쪽에서 옮겨야 모두에게 퍼진다.
    private void Teleport(Vector3 _position)
    {
        _rb.position = _position;
        // 연출 중에는 몸이 kinematic이라 속도를 쓰면 경고가 난다(이미 멈춰 있다).
        if (!_rb.isKinematic)
        {
            _rb.linearVelocity = Vector3.zero;
        }
        _networkTransform.Teleport(_position, transform.rotation, transform.localScale);
    }

    public override void OnNetworkDespawn()
    {
        _statsSubscription?.Dispose();
        _statsSubscription = null;
        ServerFeed.Cancel();
        UnbindInput();
        _isCinematic = false;
        _viewOverride = null;
        _camera.enabled = false;
        _audioListener.enabled = false;
        _registry?.Clear(this);
    }

    public override void OnDestroy()
    {
        _statsSubscription?.Dispose();
        _input?.Dispose();
        _input = null;
        base.OnDestroy();
    }

    /// <summary>서버 전용. 세계수 구역에 들어오고 나갈 때 WorldTreeZoneWatcher가 부른다.</summary>
    public void ServerSetPlainZone(bool _isInside)
    {
        if (!IsServer || _isInPlainZone.Value == _isInside)
        {
            return;
        }

        _isInPlainZone.Value = _isInside;
        WriteStats();
    }

    // 세계수 구역 안에서는 강화 없이 기본값
    private void WriteStats()
    {
        bool _isPlain = _isInPlainZone.Value;
        _attacksPerSecond.Value = _isPlain ? _statsData.AttacksPerSecond : _stats.Evaluate(StatType.AttacksPerSecond, _statsData.AttacksPerSecond);
        _moveSpeed.Value = _isPlain ? _statsData.MoveSpeed : _stats.Evaluate(StatType.MoveSpeed, _statsData.MoveSpeed);
    }

    // E를 누르면 분쇄기에 넣기를 켠다(가방이 비거나 범위를 나가면 서버가 끈다). 커서가 풀린 채(메뉴)는 누름을 무시한다.
    private void HandleInteractPressed(InputAction.CallbackContext _context)
    {
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            FeedServerRpc();
        }
    }

    // 서버에서 실행된다. 주인이 보낸 것만 받는다.
    [Rpc(SendTo.Server)]
    private void FeedServerRpc(RpcParams _rpcParams = default)
    {
        if (_rpcParams.Receive.SenderClientId != OwnerClientId)
        {
            return;
        }

        ServerFeed.Press();
    }
}
