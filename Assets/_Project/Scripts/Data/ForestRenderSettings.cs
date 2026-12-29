using System.Collections.Generic;
using UnityEngine;

// 100만 그루 숲을 그리는 수치. 보이는 거리까지 나무마다 렌더러 하나로 그리고, 더 먼 곳은 안개가 가린다. 내 둘레 나무에만 길을 막는 콜라이더를 세운다.
[CreateAssetMenu(fileName = "ForestRenderSettings", menuName = "REROOT/Forest Render Settings")]
public class ForestRenderSettings : ScriptableObject
{
    [Header("길을 막는 나무(콜라이더)")]
    [Tooltip("이 반지름(m) 안의 서 있는 나무에만 콜라이더를 세운다. 확인 간격 동안 걷는 거리보다 넉넉하면 된다.")]
    [SerializeField, Min(5f)] private float _colliderRadius = 12f;
    [Tooltip("한 프레임에 세우는 콜라이더 수 상한. 크게 움직여도 한 프레임이 튀지 않게 가까운 것부터 나눠 세운다.")]
    [SerializeField, Min(1)] private int _collidersPerFrame = 24;
    [Tooltip("보는 위치를 확인하는 간격(초). 다른 칸으로 옮겼을 때만 둘레 나무를 다시 고른다.")]
    [SerializeField, Min(0.05f)] private float _colliderCheckSeconds = 0.25f;

    [Header("나무와 안개")]
    [Tooltip("이 거리(m)까지 나무를 그린다. 그 너머는 그리지 않고 안개가 가린다.")]
    [SerializeField, Min(10f)] private float _viewDistance = 150f;
    [Tooltip("안개가 시작되는 거리(m)")]
    [SerializeField, Min(0f)] private float _fogStart = 90f;
    [Tooltip("안개가 완전히 덮는 거리(m). 보이는 거리와 같게 둔다.")]
    [SerializeField, Min(1f)] private float _fogEnd = 150f;

    [Tooltip("걷는 동안 한 프레임에 세우거나 거두는 나무 수 상한. 새로 보이는 나무는 안개 끝에서 나오므로 천천히 세워도 된다.")]
    [SerializeField, Min(1)] private int _treesPerFrame = 80;
    [Tooltip("로딩 화면 동안 한 프레임에 세우는 나무 수 상한. 로딩이 닫히기 전에 보이는 숲을 모두 세운다.")]
    [SerializeField, Min(1)] private int _loadingTreesPerFrame = 1500;

    [Tooltip("나무를 자동 단계보다 얼마나 더 단순한 메시 LOD로 그릴지(단계 수). 1이면 삼각형이 절반쯤 된다.")]
    [SerializeField, Range(0f, 4f)] private float _farTreeLodBias = 2f;

    [Header("땅 소품(풀·고사리·돌·그루터기)")]
    [Tooltip("나무 자리마다 확률로 하나씩 밑동 둘레에 놓는다(GroundPropPlacement). 보이기 전용, 콜라이더 없음.")]
    [SerializeField] private List<GroundPropKind> _groundProps = new();
    [Tooltip("이 거리(m)까지 땅 소품을 그린다. 나무 보이는 거리보다 짧게 둔다.")]
    [SerializeField, Min(5f)] private float _groundPropDistance = 70f;

    [Tooltip("땅 소품을 자동 단계보다 얼마나 더 단순한 메시 LOD로 그릴지(단계 수)")]
    [SerializeField, Range(0f, 4f)] private float _groundPropLodBias = 1f;

    public float ColliderRadius => _colliderRadius;
    public int CollidersPerFrame => _collidersPerFrame;
    public float ColliderCheckSeconds => _colliderCheckSeconds;
    public float ViewDistance => _viewDistance;
    public float FogStart => _fogStart;
    public float FogEnd => _fogEnd;
    public int TreesPerFrame => _treesPerFrame;
    public int LoadingTreesPerFrame => _loadingTreesPerFrame;
    public float FarTreeLodBias => _farTreeLodBias;
    public float GroundPropLodBias => _groundPropLodBias;
    public IReadOnlyList<GroundPropKind> GroundProps => _groundProps;
    public float GroundPropDistance => _groundPropDistance;
}
