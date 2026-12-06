using UnityEngine;

// 플레이어의 기본 능력치. 강화는 이 값을 바꾸지 않고, 쓰는 곳에서 IStatService.Evaluate로 더한다.
[CreateAssetMenu(fileName = "PlayerStats", menuName = "REROOT/Player Stats Data")]
public class PlayerStatsData : ScriptableObject
{
    [Header("이동")]
    [SerializeField] private float _moveSpeed = 5f;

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
    [Tooltip("치명타일 때 피해 배율")]
    [SerializeField, Min(1f)] private float _critMultiplier = 2f;

    public float MoveSpeed => _moveSpeed;
    public int Damage => _damage;
    public float AttacksPerSecond => _attacksPerSecond;
    public float AttackReach => _attackReach;
    public float AttackRadius => _attackRadius;
    public float CritChance => _critChance;
    public float CritMultiplier => _critMultiplier;
}
