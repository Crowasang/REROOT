using UnityEngine;

// 통나무 빨려 들어오기 수치. 내 가방에 목재가 들어올 때, 근처에서 막 쓰러진 나무에서 작은 통나무가 나한테 날아온다(내 화면에서만).
[CreateAssetMenu(fileName = "LogPullSettings", menuName = "REROOT/Log Pull Settings")]
public class LogPullSettings : ScriptableObject
{
    [Header("모양")]
    [Tooltip("날아오는 통나무 메시(바닥 통나무 WoodChunk의 Model과 같게)")]
    [SerializeField] private Mesh _logMesh;
    [Tooltip("날아오는 통나무 재질(바닥 통나무와 같게)")]
    [SerializeField] private Material _logMaterial;
    [Tooltip("통나무 기본 크기 배율")]
    [SerializeField, Min(0.01f)] private float _logScale = 0.6f;

    [Header("고르기")]
    [Tooltip("이 거리(m) 안에서 쓰러진 나무만 날린다")]
    [SerializeField, Min(1f)] private float _pullRadius = 30f;
    [Tooltip("가방이 늘기 전후 이 시간(초) 안에 쓰러진 나무만 맞춘다")]
    [SerializeField, Min(0.05f)] private float _recentSeconds = 0.4f;
    [Tooltip("가방이 는 뒤 이만큼(초) 기다렸다 맞춘다(참가자 화면은 가방 숫자가 쓰러짐보다 먼저 올 수 있다)")]
    [SerializeField, Min(0f)] private float _matchDelaySeconds = 0.1f;
    [Tooltip("한 번에 날리는 최대 개수(눈 피로 방지)")]
    [SerializeField, Min(1)] private int _maxLogsPerPull = 6;
    [Tooltip("기억하는 최근 쓰러짐 수(넘치면 오래된 것부터 버림)")]
    [SerializeField, Min(1)] private int _maxRecorded = 64;
    [Tooltip("최대 개수를 넘는 한 그루마다 커지는 크기")]
    [SerializeField, Min(0f)] private float _extraScalePerLog = 0.03f;
    [Tooltip("크기 배율 상한")]
    [SerializeField, Min(1f)] private float _maxScale = 1.6f;

    [Header("날기")]
    [Tooltip("동시에 날 수 있는 최대 개수(풀 크기)")]
    [SerializeField, Min(1)] private int _maxFlying = 24;
    [Tooltip("날아오는 시간(초)")]
    [SerializeField, Min(0.05f)] private float _flySeconds = 0.4f;
    [Tooltip("튀어 오르는 높이(m)")]
    [SerializeField, Min(0f)] private float _arcHeight = 2f;
    [Tooltip("도착할 때 크기(시작 크기 대비)")]
    [SerializeField, Range(0f, 1f)] private float _endScale = 0.3f;
    [Tooltip("도착점: 카메라에서 아래로(m). 화면 아래 가장자리 밖")]
    [SerializeField] private float _targetDown = 0.7f;
    [Tooltip("도착점: 카메라에서 앞으로(m)")]
    [SerializeField] private float _targetForward = 0.5f;

    public Mesh LogMesh => _logMesh;
    public Material LogMaterial => _logMaterial;
    public float LogScale => _logScale;
    public float PullRadius => _pullRadius;
    public float RecentSeconds => _recentSeconds;
    public float MatchDelaySeconds => _matchDelaySeconds;
    public int MaxLogsPerPull => _maxLogsPerPull;
    public int MaxRecorded => _maxRecorded;
    public float ExtraScalePerLog => _extraScalePerLog;
    public float MaxScale => _maxScale;
    public int MaxFlying => _maxFlying;
    public float FlySeconds => _flySeconds;
    public float ArcHeight => _arcHeight;
    public float EndScale => _endScale;
    public float TargetDown => _targetDown;
    public float TargetForward => _targetForward;
}
