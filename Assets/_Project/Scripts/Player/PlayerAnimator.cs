using R3;
using UnityEngine;
using VContainer;

// 플레이어 애니메이션만 맡는다: 움직이는 빠르기로 대기·달리기를 섞고, 휘두를 때 베기를 튼다.
// 이동·공격 로직은 모르고, 그 결과(속도, 휘두르기 이벤트)만 받아서 애니메이터에 넘긴다.
public class PlayerAnimator : MonoBehaviour
{
    private static readonly int SPEED_ID = Animator.StringToHash("Speed");
    private static readonly int CHOP_STATE_ID = Animator.StringToHash("Chop");
    private static readonly int ATTACK_SPEED_ID = Animator.StringToHash("AttackSpeed");
    private const string ACTION_LAYER = "Action";

    [Tooltip("모델에 붙은 애니메이터(휴머노이드)")]
    [SerializeField] private Animator _animator;
    [Tooltip("베기 상태에 쓴 클립. 길이를 읽어 공격 속도에 맞게 재생 속도를 정한다.")]
    [SerializeField] private AnimationClip _chopClip;
    [Tooltip("달리기 ↔ 대기 전환을 부드럽게 하는 시간(초)")]
    [SerializeField] private float _speedDampTime = 0.08f;
    [Tooltip("휘두를 때 베기로 넘어가는 시간(초). 길면 타격 순간이 늦게 보인다.")]
    [SerializeField] private float _chopFadeTime = 0.05f;

    private PlayerMovement _movement;
    private PlayerAttack _attack;
    private PlayerStats _stats;
    private int _actionLayer;

    private void Awake()
    {
        _movement = GetComponent<PlayerMovement>();
        _attack = GetComponent<PlayerAttack>();
        _animator.applyRootMotion = false;
        _actionLayer = _animator.GetLayerIndex(ACTION_LAYER);
    }

    private void Start()
    {
        _attack.OnSwing.Subscribe(_ => PlayChop()).AddTo(this);

        // 달리기 ↔ 대기 섞기는 매 프레임 감쇠를 줘야 부드러우므로 프레임마다 값을 넘긴다.
        Observable.EveryUpdate()
            .Where(_ => isActiveAndEnabled)
            .Subscribe(_ => _animator.SetFloat(SPEED_ID, _movement.NormalizedSpeed, _speedDampTime, Time.deltaTime))
            .AddTo(this);
    }

    [Inject]
    public void Construct(PlayerStats _stats)
    {
        this._stats = _stats;
    }

    private void PlayChop()
    {
        // 클립 한 번이 휘두르기 한 번(1 / 공격 속도) 안에 끝나도록 재생 속도를 맞춘다.
        if (_stats != null && _chopClip != null)
        {
            _animator.SetFloat(ATTACK_SPEED_ID, _chopClip.length * _stats.AttacksPerSecond.CurrentValue);
        }

        // 트리거·전환을 거치면 이전 베기가 끝나는 전환 동안 시작이 늦어져 타격 판정과 어긋난다.
        // 휘두를 때마다 베기를 처음부터 바로 시작해, 클립의 타격 프레임(50%)이 PlayerAttack의 타격 시점과 맞게 한다.
        _animator.CrossFadeInFixedTime(CHOP_STATE_ID, _chopFadeTime, _actionLayer, 0f);
    }
}
