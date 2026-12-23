using System.Collections.Generic;
using UnityEngine;

// 베인 나무가 튀어 오르며 사라지는 연출(TreePopRenderer)의 수치와 파티클 프리팹. TreeFellEffectPlayer가 쓴다.
[CreateAssetMenu(fileName = "TreeFellEffect", menuName = "REROOT/Tree Fell Effect")]
public class TreeFellEffect : ScriptableObject
{
    [Header("튀는 모습")]
    [Tooltip("튀어 오른 뒤 사라지기까지(초)")]
    [SerializeField, Min(0.1f)] private float _duration = 0.55f;
    [Tooltip("솟는 높이(m)")]
    [SerializeField, Min(0f)] private float _popHeight = 3.2f;
    [Tooltip("벤 사람 반대쪽으로 밀려나는 거리(m)")]
    [SerializeField, Min(0f)] private float _popDistance = 3.5f;
    [Tooltip("날아가며 구르는 각도(도)")]
    [SerializeField] private float _popSpinDegrees = 230f;
    [Tooltip("날아가는 방향이 좌우로 흩어지는 각도(도)")]
    [SerializeField, Range(0f, 180f)] private float _popSpread = 35f;
    [Tooltip("맞는 순간 위로 길쭉해지는 정도(0.3이면 30%)")]
    [SerializeField, Range(0f, 1f)] private float _popStretch = 0.3f;
    [Tooltip("이 비율이 지나면 작아지기 시작한다(0~1)")]
    [SerializeField, Range(0f, 0.95f)] private float _popShrinkStart = 0.55f;
    [Tooltip("맞는 순간 덮는 색과 세기, 길이(초)")]
    [SerializeField] private Color _popFlashColor = new(1f, 0.93f, 0.75f);
    [SerializeField, Range(0f, 1f)] private float _popFlashStrength = 0.18f;
    [SerializeField, Min(0f)] private float _popFlashSeconds = 0.05f;
    [Tooltip("한꺼번에 튀는 나무 수 상한. 넘는 나무는 그냥 사라진다.")]
    [SerializeField, Min(0)] private int _popMaxCount = 600;
    [Tooltip("멀수록 단순하게 그리는 거리(m, 가까운 것부터). 첫 거리 안쪽만 그림자를 그린다")]
    [SerializeField] private float[] _popDetailDistances = { 10f, 20f, 40f };
    [Tooltip("한꺼번에 이만큼 튀면 한 단계, 4배면 두 단계 더 단순하게 그린다")]
    [SerializeField, Min(1)] private int _popCrowdCount = 60;

    [Header("파티클 프리팹")]
    [SerializeField] private ParticleSystem _dustPrefab;
    [SerializeField] private ParticleSystem _debrisPrefab;
    [Tooltip("치명타로 맞은 자리에 튀는 금빛 불꽃(쓰러지지 않아도). 비우면 안 나온다")]
    [SerializeField] private ParticleSystem _critSparkPrefab;
    [Tooltip("파티클이 다 사라질 때까지 기다린 뒤 풀로 돌려보내는 시간(초)")]
    [SerializeField, Min(0.1f)] private float _particleLifetime = 2f;
    [Tooltip("파티클 풀의 처음 크기(종류마다)")]
    [SerializeField, Min(1)] private int _poolDefaultCapacity = 16;
    [Tooltip("파티클 풀이 가질 수 있는 최대 크기(종류마다)")]
    [SerializeField, Min(1)] private int _poolMaxSize = 64;

    public float Duration => _duration;
    public float PopHeight => _popHeight;
    public float PopDistance => _popDistance;
    public float PopSpinDegrees => _popSpinDegrees;
    public float PopSpread => _popSpread;
    public float PopStretch => _popStretch;
    public float PopShrinkStart => _popShrinkStart;
    public Color PopFlashColor => _popFlashColor;
    public float PopFlashStrength => _popFlashStrength;
    public float PopFlashSeconds => _popFlashSeconds;
    public int PopMaxCount => _popMaxCount;
    public IReadOnlyList<float> PopDetailDistances => _popDetailDistances;
    public int PopCrowdCount => _popCrowdCount;
    public ParticleSystem DustPrefab => _dustPrefab;
    public ParticleSystem DebrisPrefab => _debrisPrefab;
    public ParticleSystem CritSparkPrefab => _critSparkPrefab;
    public float ParticleLifetime => _particleLifetime;
    public int PoolDefaultCapacity => _poolDefaultCapacity;
    public int PoolMaxSize => _poolMaxSize;
}
