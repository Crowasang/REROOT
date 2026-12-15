using R3;
using Unity.Netcode;
using UnityEngine;

// 일꾼 몸 애니메이션(모든 화면). 서버가 휘두른 횟수·빠르기를 알리고, 걷기는 위치 변화로 구한다(CoopPlayerAnimator와 같은 식).
public class CrewAnimator : NetworkBehaviour
{
    private static readonly int SPEED_ID = Animator.StringToHash("Speed");
    private static readonly int CHOP_STATE_ID = Animator.StringToHash("Chop");
    private static readonly int ATTACK_SPEED_ID = Animator.StringToHash("AttackSpeed");
    private const string ACTION_LAYER = "Action";

    [Tooltip("일꾼 몸 애니메이터(휴머노이드, 플레이어 몸 컨트롤러 재사용)")]
    [SerializeField] private Animator _bodyAnimator;
    [Tooltip("베기 클립. 길이를 읽어 휘두르기 빠르기에 맞게 재생 속도를 정한다.")]
    [SerializeField] private AnimationClip _chopClip;
    [Tooltip("빠르기를 부드럽게 따라가는 시간(초)")]
    [SerializeField] private float _speedSmoothTime = 0.15f;
    [Tooltip("휘두를 때 베기로 넘어가는 시간(초)")]
    [SerializeField] private float _chopFadeTime = 0.05f;

    private readonly NetworkVariable<int> _swingCount = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<float> _swingsPerSecond = new(1f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<float> _moveSpeed = new(1f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly CompositeDisposable _spawnDisposables = new();
    private Vector3 _lastPosition;
    private float _smoothedSpeed;

    private void Awake()
    {
        _bodyAnimator.applyRootMotion = false;
    }

    public override void OnNetworkSpawn()
    {
        _lastPosition = transform.position;
        _smoothedSpeed = 0f;
        _bodyAnimator.SetFloat(SPEED_ID, 0f);
        if (!IsServer)
        {
            _swingCount.OnValueChanged += HandleSwingCountChanged;
        }

        Observable.EveryUpdate()
            .Subscribe(_ => UpdateSpeed())
            .AddTo(_spawnDisposables);
    }

    public override void OnNetworkDespawn()
    {
        _swingCount.OnValueChanged -= HandleSwingCountChanged;
        _spawnDisposables.Clear();
    }

    public override void OnDestroy()
    {
        _spawnDisposables.Dispose();
        base.OnDestroy();
    }

    /// <summary>서버 전용. 걷기 최고 빠르기(대기·달리기 섞는 기준)를 알린다.</summary>
    public void ServerSetMoveSpeed(float _speed)
    {
        if (!Mathf.Approximately(_moveSpeed.Value, _speed))
        {
            _moveSpeed.Value = _speed;
        }
    }

    /// <summary>서버 전용. 한 번 휘두른다(호스트 화면은 바로, 다른 화면은 횟수 변화로 재생).</summary>
    public void ServerSwing(float _swingsPerSecondValue)
    {
        _swingsPerSecond.Value = _swingsPerSecondValue;
        _swingCount.Value++;
        PlayChop();
    }

    private void HandleSwingCountChanged(int _previous, int _current)
    {
        PlayChop();
    }

    private void PlayChop()
    {
        if (!_bodyAnimator.isActiveAndEnabled)
        {
            return;
        }

        _bodyAnimator.SetFloat(ATTACK_SPEED_ID, PlayerAnimationMath.ChopPlaybackSpeed(_chopClip.length, _swingsPerSecond.Value));
        _bodyAnimator.CrossFadeInFixedTime(CHOP_STATE_ID, _chopFadeTime, _bodyAnimator.GetLayerIndex(ACTION_LAYER), 0f);
    }

    private void UpdateSpeed()
    {
        Vector3 _position = transform.position;
        _smoothedSpeed = PlayerAnimationMath.SmoothedSpeed(_smoothedSpeed, _position - _lastPosition, Time.deltaTime, _speedSmoothTime);
        _lastPosition = _position;
        _bodyAnimator.SetFloat(SPEED_ID, PlayerAnimationMath.SpeedRatio(_smoothedSpeed, _moveSpeed.Value));
    }
}
