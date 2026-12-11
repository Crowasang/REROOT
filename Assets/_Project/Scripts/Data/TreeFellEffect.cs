using UnityEngine;

// 나무가 쓰러질 때 옆으로 눕지 않고 제자리에서 와르르 무너지는 연출의 수치와 파티클 프리팹.
// TreeSpawner에 넣으면 그 숲의 나무가 이 연출을 쓰고, 비워 두면 기존(회색으로 물들고 사라짐) 연출이다.
[CreateAssetMenu(fileName = "TreeFellEffect", menuName = "REROOT/Tree Fell Effect")]
public class TreeFellEffect : ScriptableObject
{
    [Header("무너짐 모습")]
    [Tooltip("전체 길이(초). 이 시간이 지나야 나무가 풀로 돌아가고 OnTreeFelled가 발행된다.")]
    [SerializeField, Min(0.1f)] private float _duration = 0.7f;
    [Tooltip("전체 중 휘청거리기만 하는 앞부분 비율(0~0.9)")]
    [SerializeField, Range(0f, 0.9f)] private float _wobbleRatio = 0.25f;
    [Tooltip("휘청거리는 좌우 거리(m)")]
    [SerializeField, Min(0f)] private float _wobbleStrength = 0.08f;
    [Tooltip("주저앉으며 가로가 커지는 정도(0.2면 20%)")]
    [SerializeField, Min(0f)] private float _widthGrowth = 0.2f;
    [Tooltip("무너지며 기울어지는 각도(도)")]
    [SerializeField] private float _tiltDegrees = 8f;

    [Header("파티클 프리팹")]
    [SerializeField] private ParticleSystem _leafPrefab;
    [SerializeField] private ParticleSystem _dustPrefab;
    [SerializeField] private ParticleSystem _debrisPrefab;
    [Tooltip("치명타로 맞은 자리에 튀는 금빛 불꽃(쓰러지지 않아도). 비우면 안 나온다")]
    [SerializeField] private ParticleSystem _critSparkPrefab;
    [Tooltip("잎 터짐을 놓는 높이. 나무 높이(렌더러 bounds)의 몇 퍼센트 위치인지(0~1)")]
    [SerializeField, Range(0f, 1f)] private float _leafHeightRatio = 0.75f;
    [Tooltip("파티클이 다 사라질 때까지 기다린 뒤 풀로 돌려보내는 시간(초)")]
    [SerializeField, Min(0.1f)] private float _particleLifetime = 2f;
    [Tooltip("파티클 풀의 처음 크기(종류마다)")]
    [SerializeField, Min(1)] private int _poolDefaultCapacity = 16;
    [Tooltip("파티클 풀이 가질 수 있는 최대 크기(종류마다)")]
    [SerializeField, Min(1)] private int _poolMaxSize = 64;

    public float Duration => _duration;
    public float WobbleRatio => _wobbleRatio;
    public float WobbleStrength => _wobbleStrength;
    public float WidthGrowth => _widthGrowth;
    public float TiltDegrees => _tiltDegrees;
    public ParticleSystem LeafPrefab => _leafPrefab;
    public ParticleSystem DustPrefab => _dustPrefab;
    public ParticleSystem DebrisPrefab => _debrisPrefab;
    public ParticleSystem CritSparkPrefab => _critSparkPrefab;
    public float LeafHeightRatio => _leafHeightRatio;
    public float ParticleLifetime => _particleLifetime;
    public int PoolDefaultCapacity => _poolDefaultCapacity;
    public int PoolMaxSize => _poolMaxSize;
}
