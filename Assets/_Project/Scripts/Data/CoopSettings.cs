using System.Collections.Generic;
using UnityEngine;

// 1인칭 협동 모드(CoopScene)의 수치. 네트워크·배낭·분쇄기·시점 값을 한 곳에 둔다.
[CreateAssetMenu(fileName = "CoopSettings", menuName = "REROOT/Coop Settings")]
public class CoopSettings : ScriptableObject
{
    [Header("방")]
    [Tooltip("호스트를 포함한 최대 인원")]
    [SerializeField, Min(1)] private int _maxPlayers = 4;

    [Header("목재")]
    [Tooltip("배낭에 담을 수 있는 목재 양(조각 하나가 WoodPerChunk만큼 담고 있다. 기본 40 = 통나무 8개)")]
    [SerializeField, Min(1)] private int _backpackCapacity = 40;
    [Tooltip("목재 조각 하나가 담고 있는 목재 양")]
    [SerializeField, Min(1)] private int _woodPerChunk = 5;
    [Tooltip("바닥에 동시에 놓일 수 있는 목재 조각 수")]
    [SerializeField, Min(1)] private int _floorChunkLimit = 300;
    [Tooltip("목재 조각을 줍는 거리(m). 조각의 줍기 트리거 반지름으로 쓴다.")]
    [SerializeField, Min(0.1f)] private float _pickupRadius = 1f;
    [Tooltip("나무가 쓰러진 자리에서 조각이 생기는 높이(m)")]
    [SerializeField, Min(0f)] private float _chunkSpawnHeight = 0.4f;
    [Tooltip("조각이 생기는 자리를 나무 밑동에서 흩뿌리는 반지름(m)")]
    [SerializeField, Min(0f)] private float _chunkScatterRadius = 0.3f;
    [Tooltip("조각이 튀어나가는 바깥쪽 속도(m/s)")]
    [SerializeField, Min(0f)] private float _chunkLaunchOutward = 2.5f;
    [Tooltip("조각이 튀어 오르는 위쪽 속도(m/s)")]
    [SerializeField, Min(0f)] private float _chunkLaunchUp = 3f;

    [Header("분쇄기")]
    [Tooltip("넣기 속도의 최소값(1초에 넣는 목재 양). 가방이 아주 작을 때만 쓰인다.")]
    [SerializeField, Min(0f)] private float _feedWoodPerSecond = 4f;
    [Tooltip("가득 찬 가방을 분쇄기에 다 넣는 데 걸리는 시간(초). 가방이 커져도 이 시간 안에 비운다(넣기 강화는 배율로 더 빠르게).")]
    [SerializeField, Min(0.05f)] private float _feedEmptySeconds = 2f;
    [Tooltip("분쇄기가 안에 든 목재를 1초에 갈아 돈으로 바꾸는 양(최대 인원 기준. 인원이 적으면 아래 배율만큼 느리다)")]
    [SerializeField, Min(0f)] private float _grindWoodPerSecond = 1f;
    [Tooltip("접속 인원(1명, 2명, …)마다 분쇄 속도 배율. 전체 속도에 곱한다(혼자 1, 사람이 많으면 베는 양도 늘어 처음부터 더 빨리 간다). 엔딩까지 시간을 이 값으로 맞춘다(한 명 줄 때마다 약 50% 길게). 비우면 늘 1.")]
    [SerializeField] private float[] _grindSpeedByPlayers = { };
    [Tooltip("넣은 목재 하나가 플레이어 손에서 투입구까지 날아가는 시간(초). 날아가는 동안은 투입구에 들어가지 않는다.")]
    [SerializeField, Min(0.05f)] private float _feedFlightSeconds = 0.6f;
    [Tooltip("목재 1을 갈았을 때 받는 돈")]
    [SerializeField, Min(0)] private int _moneyPerWood = 1;
    [Tooltip("분쇄기에 넣을 수 있는 거리")]
    [SerializeField, Min(0f)] private float _grindRange = 3f;

    [Header("목재 회수")]
    [Tooltip("회수 기본 간격(초). 강화(RecallInterval)가 줄인다. 회수는 강화(RecallRatio)로 열린다.")]
    [SerializeField, Min(1f)] private float _recallIntervalSeconds = 30f;

    [Header("목재 순간이동(Q)")]
    [Tooltip("기본 대기 시간(초). 강화(WarpCooldown)가 줄인다.")]
    [SerializeField, Min(0f)] private float _warpCooldownSeconds = 60f;

    [Header("전투 검사(서버)")]
    [Tooltip("보낸 눈 위치가 서버가 아는 플레이어 위치에서 이만큼 넘게 떨어지면 타격을 무시한다(m)")]
    [SerializeField, Min(0.1f)] private float _maxEyeDistance = 3f;
    [Tooltip("타격 간격 하한 비율. 공격 속도 간격(1/APS)에 곱해, 이보다 빨리 온 타격은 버린다(0.8 = 20% 여유).")]
    [SerializeField, Range(0.1f, 1f)] private float _hitRateTolerance = 0.8f;

    [Header("시점")]
    [Tooltip("마우스 이동량에 곱하는 시점 회전 감도")]
    [SerializeField, Min(0f)] private float _lookSensitivity = 0.1f;
    [Tooltip("내려다볼 수 있는 가장 낮은 각도")]
    [SerializeField] private float _minPitch = -85f;
    [Tooltip("올려다볼 수 있는 가장 높은 각도")]
    [SerializeField] private float _maxPitch = 85f;

    [Header("스폰")]
    [Tooltip("숲 가운데에서 참가자끼리 떨어져 서는 거리(m). 호스트는 가운데, 다른 사람은 이 거리의 1배·2배 둘레에 선다.")]
    [SerializeField, Min(0.5f)] private float _spawnSpacing = 1.5f;

    [Header("인원 보정")]
    [Tooltip("호스트 외 한 명이 늘 때마다 나무 체력에 더하는 비율(0.5 = +50%)")]
    [SerializeField, Min(0f)] private float _hpPerExtraPlayer = 0f;
    [Tooltip("호스트 외 한 명이 늘 때마다 보상에 더하는 비율(0.5 = +50%)")]
    [SerializeField, Min(0f)] private float _rewardPerExtraPlayer = 0f;

    [Header("숲")]
    [Tooltip("협동 숲에 깔 스테이지(나무 2종과 배치 비율)")]
    [SerializeField] private StageData _treeLayoutStage;
    [Tooltip("최종 목표 나무 수(이만큼 베면 세계수로 가는 길이 열린다). HUD에 벤 수 / 이 값으로 보인다.")]
    [SerializeField, Min(1)] private int _treeGoal = 1000000;
    [Tooltip("나무 밑동 사이 격자 간격(m). 간격 - 밑동 지름이 플레이어 폭보다 작아야 베지 않고는 지나갈 수 없다.")]
    [SerializeField, Min(0.5f)] private float _treeSpacing = 2.5f;
    [Tooltip("숲을 나누는 칸(청크) 한 변의 자리 수. 20이면 칸 하나가 20×20 자리(간격 2.5m면 50m).")]
    [SerializeField, Min(1)] private int _treeChunkCells = 20;
    [Tooltip("숲 가운데(스폰·분쇄기 자리)를 비우는 반지름(m)")]
    [SerializeField, Min(0f)] private float _treeClearRadius = 14f;
    [Tooltip("격자 자리에서 나무를 흔드는 거리(m). 간격의 절반을 넘지 않는다.")]
    [SerializeField, Min(0f)] private float _treeJitter = 0.6f;
    [Tooltip("나무 기본 크기(배율)")]
    [SerializeField, Min(0.1f)] private float _treeBaseScale = 2.5f;
    [Tooltip("나무마다 크기를 흔드는 비율(0.2 = ±20%)")]
    [SerializeField, Range(0f, 0.9f)] private float _treeScaleVariation = 0.2f;
    [Tooltip("나무 줄기 반지름(크기 1 기준, m). 나무 크기를 곱해 공격이 줄기에 닿는지 잰다. 나무 프리팹 콜라이더 반지름과 맞춘다.")]
    [SerializeField, Min(0.01f)] private float _treeTrunkRadius = 0.3f;
    [Tooltip("나무 단단함 기준 거리(m). 숲 가운데서 이 거리만큼 멀어질 때마다 체력·보상 배율이 아래 값만큼 오른다.")]
    [SerializeField, Min(1f)] private float _treeHardnessDistance = 100f;
    [Tooltip("기준 거리마다 늘어나는 체력·보상 배율(0.5 = 100m마다 +50%, 0 = 어디서나 같음)")]
    [SerializeField, Min(0f)] private float _treeHardnessPerDistance = 0.5f;
    [Tooltip("체력에만 더하는 거리 제곱 몫(0.25 = 100m에서 +0.25배, 500m에서 +6.25배, 1000m에서 +25배). 너무 크면 한 방에 넘어가던 나무가 후반에 다시 여러 대가 된다. 보상에는 곱하지 않는다.")]
    [SerializeField, Min(0f)] private float _treeHealthSquaredGrowth;
    [Tooltip("배치 규칙 버전. 배치 값이나 계산을 바꾸면 올린다. 세이브의 버전과 다르면 숲만 새로 깐다(돈·강화는 그대로).")]
    [SerializeField, Min(1)] private int _forestLayoutVersion = 1;
    [Tooltip("나무 타격을 네트워크 틱마다 묶어 보낼 때 RPC 하나에 담는 최대 타격 수. 타격 하나는 8바이트라 480이면 약 3.8KB(Transport 기본 최대 6KB 아래).")]
    [SerializeField, Min(1)] private int _hitBatchSize = 480;

    [Header("호스트 세이브")]
    [Tooltip("호스트가 협동 세계를 자동 저장하는 간격(초). 강화 구매·나가기·게임 종료 때도 저장한다.")]
    [SerializeField, Min(5f)] private float _autoSaveSeconds = 30f;

    public int MaxPlayers => _maxPlayers;
    public int BackpackCapacity => _backpackCapacity;
    public int WoodPerChunk => _woodPerChunk;
    public int FloorChunkLimit => _floorChunkLimit;
    public float PickupRadius => _pickupRadius;
    public float ChunkSpawnHeight => _chunkSpawnHeight;
    public float ChunkScatterRadius => _chunkScatterRadius;
    public float ChunkLaunchOutward => _chunkLaunchOutward;
    public float ChunkLaunchUp => _chunkLaunchUp;
    public float FeedWoodPerSecond => _feedWoodPerSecond;
    public float FeedEmptySeconds => _feedEmptySeconds;
    public float GrindWoodPerSecond => _grindWoodPerSecond;
    public IReadOnlyList<float> GrindSpeedByPlayers => _grindSpeedByPlayers;
    public float FeedFlightSeconds => _feedFlightSeconds;
    public int MoneyPerWood => _moneyPerWood;
    public float GrindRange => _grindRange;
    public float RecallIntervalSeconds => _recallIntervalSeconds;
    public float WarpCooldownSeconds => _warpCooldownSeconds;
    public float MaxEyeDistance => _maxEyeDistance;
    public float HitRateTolerance => _hitRateTolerance;
    public float LookSensitivity => _lookSensitivity;
    public float MinPitch => _minPitch;
    public float MaxPitch => _maxPitch;
    public float SpawnSpacing => _spawnSpacing;
    public float HpPerExtraPlayer => _hpPerExtraPlayer;
    public float RewardPerExtraPlayer => _rewardPerExtraPlayer;
    public StageData TreeLayoutStage => _treeLayoutStage;
    public int TreeGoal => _treeGoal;

    /// <summary>숲에 까는 나무 수. 세계수가 100만 번째 나무라 목표보다 1그루 적다.</summary>
    public int ForestTreeCount => Mathf.Max(1, _treeGoal - 1);
    public float TreeSpacing => _treeSpacing;
    public int TreeChunkCells => _treeChunkCells;
    public float TreeClearRadius => _treeClearRadius;
    public float TreeJitter => _treeJitter;
    public float TreeBaseScale => _treeBaseScale;
    public float TreeScaleVariation => _treeScaleVariation;
    public float TreeTrunkRadius => _treeTrunkRadius;
    public float TreeHardnessDistance => _treeHardnessDistance;
    public float TreeHardnessPerDistance => _treeHardnessPerDistance;
    public float TreeHealthSquaredGrowth => _treeHealthSquaredGrowth;
    public int ForestLayoutVersion => _forestLayoutVersion;
    public float AutoSaveSeconds => _autoSaveSeconds;
    public int HitBatchSize => _hitBatchSize;
}
