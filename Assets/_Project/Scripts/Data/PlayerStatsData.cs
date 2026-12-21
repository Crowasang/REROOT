using UnityEngine;

// 플레이어의 기본 능력치. 강화는 이 값을 바꾸지 않고, 쓰는 곳에서 IStatService.Evaluate로 더한다.
[CreateAssetMenu(fileName = "PlayerStats", menuName = "REROOT/Player Stats Data")]
public class PlayerStatsData : ScriptableObject
{
    [Header("이동")]
    [SerializeField] private float _moveSpeed = 5f;

    [Header("점프")]
    [Tooltip("뛰었을 때 발이 올라가는 높이(m). 통나무·바위는 넘고 나무·벽은 못 넘는다.")]
    [SerializeField, Min(0f)] private float _jumpHeight = 1.4f;
    [Tooltip("공중에서 받는 중력 배율(0~1). 낮을수록 붕 떠서 천천히 내려온다.")]
    [SerializeField, Range(0.1f, 1f)] private float _airGravityScale = 0.85f;
    [Tooltip("땅에 닿기 직전에 눌러도 닿자마자 뛰는 시간(초)")]
    [SerializeField, Min(0f)] private float _jumpBufferSeconds = 0.12f;
    [Tooltip("땅을 벗어난 직후에도 뛸 수 있는 시간(초)")]
    [SerializeField, Min(0f)] private float _coyoteSeconds = 0.1f;

    [Header("공격")]
    [SerializeField] private int _damage = 1;
    [Tooltip("공격 버튼을 누르고 있는 동안 1초에 휘두르는 횟수")]
    [SerializeField] private float _attacksPerSecond = 1.4f;
    [Tooltip("플레이어 중심에서 타격 범위 중심까지의 거리. 나무에 붙어 섰을 때(중심 거리 약 0.65) 범위 중심이 밑동 근처에 오도록 둔다.")]
    [SerializeField] private float _attackReach = 0.75f;
    [Tooltip("타격 범위의 반지름. 나무 간격 1, 밑동 반지름 0.3 기준: 0.35면 정면 1그루·나무 사이 2그루, 0.65를 넘으면 3그루 이상.")]
    [SerializeField] private float _attackRadius = 0.35f;

    [Header("치명타")]
    [Tooltip("기본 치명타 확률(0~1). 강화(CritChance)로만 오른다.")]
    [SerializeField, Range(0f, 1f)] private float _critChance = 0f;
    [Tooltip("크게 베기(치명타)일 때 넓이 배율. 유물처럼 단단한 나무에는 피해 배율로도 쓴다.")]
    [SerializeField, Min(1f)] private float _critMultiplier = 2f;

    [Header("스킬 — 확률은 강화(StatType)로만 오른다")]
    [Tooltip("도끼 던지기: 앞으로 날아가는 거리")]
    [SerializeField, Min(0.5f)] private float _axeThrowRange = 6f;
    [Tooltip("도끼 던지기: 갔다 돌아오는 시간(초)")]
    [SerializeField, Min(0.1f)] private float _axeThrowDuration = 0.7f;
    [Tooltip("도끼 던지기: 날아가는 도끼의 최소 판정 반지름(베는 범위가 더 넓으면 그만큼 넓어진다)")]
    [SerializeField, Min(0.05f)] private float _axeThrowRadius = 0.6f;
    [Tooltip("도끼 던지기: 범위가 넓어질 때 도끼 모델이 커지는 한도(배율)")]
    [SerializeField, Min(1f)] private float _axeThrowMaxScale = 4f;
    [Tooltip("도끼 던지기: 1초에 도는 각도(연출)")]
    [SerializeField] private float _axeThrowSpin = 1080f;
    [Tooltip("번개: 플레이어 둘레에서 나무를 고르는 반지름")]
    [SerializeField, Min(0.5f)] private float _lightningRadius = 5f;
    [Tooltip("번개: 한 번에 맞는 나무 수")]
    [SerializeField, Min(1)] private int _lightningMaxTargets = 5;
    [Tooltip("번개: 기본 피해 배율")]
    [SerializeField, Min(0f)] private float _lightningDamageMultiplier = 2f;
    [Tooltip("번개: 옆 나무로 튀는 반지름")]
    [SerializeField, Min(0.5f)] private float _lightningChainRadius = 3f;
    [Tooltip("파편: 쓰러진 나무 둘레 반지름")]
    [SerializeField, Min(0.5f)] private float _splinterRadius = 1.5f;
    [Tooltip("파편: 휘두르기 한 번의 연쇄가 칠 수 있는 최대 나무 수(서버 한 프레임 일의 상한)")]
    [SerializeField, Min(1)] private int _splinterMaxHits = 200;

    public float MoveSpeed => _moveSpeed;
    public float JumpHeight => _jumpHeight;
    public float AirGravityScale => _airGravityScale;
    public float JumpBufferSeconds => _jumpBufferSeconds;
    public float CoyoteSeconds => _coyoteSeconds;
    public int Damage => _damage;
    public float AttacksPerSecond => _attacksPerSecond;
    public float AttackReach => _attackReach;
    public float AttackRadius => _attackRadius;
    public float CritChance => _critChance;
    public float CritMultiplier => _critMultiplier;
    public float AxeThrowRange => _axeThrowRange;
    public float AxeThrowDuration => _axeThrowDuration;
    public float AxeThrowRadius => _axeThrowRadius;
    public float AxeThrowMaxScale => _axeThrowMaxScale;
    public float AxeThrowSpin => _axeThrowSpin;
    public float LightningRadius => _lightningRadius;
    public int LightningMaxTargets => _lightningMaxTargets;
    public float LightningDamageMultiplier => _lightningDamageMultiplier;
    public float LightningChainRadius => _lightningChainRadius;
    public float SplinterRadius => _splinterRadius;
    public int SplinterMaxHits => _splinterMaxHits;
}
