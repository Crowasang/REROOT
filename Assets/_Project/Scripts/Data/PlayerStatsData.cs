using UnityEngine;

// 플레이어의 기본 능력치. 강화는 이 값을 바꾸지 않고, 실행 중 값(PlayerStats)을 바꾼다.
[CreateAssetMenu(fileName = "PlayerStats", menuName = "REROOT/Player Stats Data")]
public class PlayerStatsData : ScriptableObject
{
    [Header("이동")]
    [SerializeField] private float _moveSpeed = 5f;
    [Tooltip("바라보는 방향으로 몸을 돌리는 속도(도/초)")]
    [SerializeField] private float _turnSpeed = 900f;

    [Header("공격")]
    [SerializeField] private int _damage = 1;
    [Tooltip("공격 버튼을 누르고 있는 동안 1초에 휘두르는 횟수")]
    [SerializeField] private float _attacksPerSecond = 1.4f;
    [Tooltip("플레이어 중심에서 타격 범위 중심까지의 거리. 나무에 붙어 섰을 때(중심 거리 약 0.65) 범위 중심이 밑동 근처에 오도록 둔다.")]
    [SerializeField] private float _attackReach = 0.75f;
    [Tooltip("타격 범위의 반지름. 나무 간격 1, 밑동 반지름 0.3 기준: 0.35면 정면 1그루·나무 사이 2그루, 0.65를 넘으면 3그루 이상.")]
    [SerializeField] private float _attackRadius = 0.35f;
    [Tooltip("바닥에서 타격 범위 중심까지의 높이. 나무 밑동 콜라이더에 닿는 높이로 둔다.")]
    [SerializeField] private float _attackHeight = 0.5f;

    [Header("치명타")]
    [Tooltip("기본 치명타 확률(0~1). 강화(CritChance)로만 오른다.")]
    [SerializeField, Range(0f, 1f)] private float _critChance = 0f;
    [Tooltip("치명타일 때 피해 배율")]
    [SerializeField, Min(1f)] private float _critMultiplier = 2f;

    [Header("도끼 날리기 (환생 영구 강화)")]
    [Tooltip("기본 확률(0~1). 강화(AxeThrowChance)로만 오른다.")]
    [SerializeField, Range(0f, 1f)] private float _axeThrowChance = 0f;
    [Tooltip("플레이어에서 날아가는 거리")]
    [SerializeField, Min(0.5f)] private float _axeThrowRange = 6f;
    [Tooltip("날아갔다 돌아오는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.1f)] private float _axeThrowDuration = 0.7f;
    [Tooltip("날아가는 도끼의 타격 반지름. 가는 길·오는 길에 한 번씩 맞는다.")]
    [SerializeField, Min(0.05f)] private float _axeThrowRadius = 0.6f;
    [Tooltip("날아가는 도끼의 회전 속도(도/초)")]
    [SerializeField] private float _axeThrowSpin = 1080f;

    [Header("번개 (환생 영구 강화)")]
    [Tooltip("기본 확률(0~1). 강화(LightningChance)로만 오른다.")]
    [SerializeField, Range(0f, 1f)] private float _lightningChance = 0f;
    [Tooltip("플레이어 둘레에서 번개가 떨어질 수 있는 반경")]
    [SerializeField, Min(0.5f)] private float _lightningRadius = 5f;
    [Tooltip("한 번에 맞는 최대 나무 수(가까운 순)")]
    [SerializeField, Min(1)] private int _lightningMaxTargets = 5;
    [Tooltip("번개 피해 = 공격력 × 이 배율")]
    [SerializeField, Min(0f)] private float _lightningDamageMultiplier = 2f;
    [Tooltip("튀기기(Lightning 2단계): 맞은 나무에서 옆 나무로 튈 수 있는 거리. 피해는 번개와 같다.")]
    [SerializeField, Min(0.5f)] private float _lightningChainRadius = 3f;

    [Header("Splinter (일반 강화)")]
    [Tooltip("쓰러진 나무 둘레에서 Splinter 피해가 닿는 반경")]
    [SerializeField, Min(0.5f)] private float _splinterRadius = 1.5f;

    public float MoveSpeed => _moveSpeed;
    public float TurnSpeed => _turnSpeed;
    public int Damage => _damage;
    public float AttacksPerSecond => _attacksPerSecond;
    public float AttackReach => _attackReach;
    public float AttackRadius => _attackRadius;
    public float AttackHeight => _attackHeight;
    public float CritChance => _critChance;
    public float CritMultiplier => _critMultiplier;
    public float AxeThrowChance => _axeThrowChance;
    public float AxeThrowRange => _axeThrowRange;
    public float AxeThrowDuration => _axeThrowDuration;
    public float AxeThrowRadius => _axeThrowRadius;
    public float AxeThrowSpin => _axeThrowSpin;
    public float LightningChance => _lightningChance;
    public float LightningRadius => _lightningRadius;
    public int LightningMaxTargets => _lightningMaxTargets;
    public float LightningDamageMultiplier => _lightningDamageMultiplier;
    public float LightningChainRadius => _lightningChainRadius;
    public float SplinterRadius => _splinterRadius;
}
