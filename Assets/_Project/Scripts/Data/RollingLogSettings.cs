using UnityEngine;

// 굴러가는 통나무 수치. 나올 확률(StatType.RollingLogChance)과 구르는 거리(StatType.RollingLogDistance)는 강화가 올린다.
[CreateAssetMenu(fileName = "RollingLogSettings", menuName = "REROOT/Rolling Log Settings")]
public class RollingLogSettings : ScriptableObject
{
    [Header("판정(서버)")]
    [Tooltip("구르는 거리의 기본값(m)")]
    [SerializeField, Min(1f)] private float _baseDistance = 12f;
    [Tooltip("통나무 길이 = 공격 범위(반지름)의 이 배수. 도끼가 커지면 통나무도 커진다.")]
    [SerializeField, Min(0.1f)] private float _widthShare = 1f;
    [Tooltip("통나무 길이의 하한(m)")]
    [SerializeField, Min(0.5f)] private float _minWidth = 4f;
    [Tooltip("구르는 속도(m/초)")]
    [SerializeField, Min(1f)] private float _speed = 13f;
    [Tooltip("마지막 나무를 지나 더 구르는 거리(m)")]
    [SerializeField, Min(0f)] private float _stopMargin = 3f;
    [Tooltip("숲 전체에서 한꺼번에 구르는 최대 개수. 넘으면 새로 나오지 않는다.")]
    [SerializeField, Min(1)] private int _maxActive = 8;
    [Tooltip("통나무 하나가 네트워크 틱 한 번에 쓰러뜨리는 최대 나무 수")]
    [SerializeField, Min(1)] private int _maxFellsPerTick = 30;

    [Header("모습(모든 화면)")]
    [SerializeField] private Mesh _logMesh;
    [SerializeField] private Material _logMaterial;
    [Tooltip("통나무 굵기(반지름) = 길이의 이 비율")]
    [SerializeField, Min(0.01f)] private float _radiusShare = 0.15f;
    [SerializeField, Min(0.1f)] private float _minRadius = 0.6f;
    [SerializeField, Min(0.1f)] private float _maxRadius = 1.6f;
    [Tooltip("구르며 튀는 높이 = 굵기의 이 비율")]
    [SerializeField, Min(0f)] private float _hopShare = 0.35f;
    [Tooltip("한 번 튀는 동안 가는 거리(m)")]
    [SerializeField, Min(0.5f)] private float _hopDistance = 5f;
    [Tooltip("멈춘 뒤 사라지는 시간(초)")]
    [SerializeField, Min(0.05f)] private float _vanishSeconds = 0.3f;
    [Tooltip("1m 구를 때 나는 흙먼지 수")]
    [SerializeField, Min(0f)] private float _dustPerMeter = 1.5f;

    public float BaseDistance => _baseDistance;
    public float WidthShare => _widthShare;
    public float MinWidth => _minWidth;
    public float Speed => _speed;
    public float StopMargin => _stopMargin;
    public int MaxActive => _maxActive;
    public int MaxFellsPerTick => _maxFellsPerTick;
    public Mesh LogMesh => _logMesh;
    public Material LogMaterial => _logMaterial;
    public float RadiusShare => _radiusShare;
    public float MinRadius => _minRadius;
    public float MaxRadius => _maxRadius;
    public float HopShare => _hopShare;
    public float HopDistance => _hopDistance;
    public float VanishSeconds => _vanishSeconds;
    public float DustPerMeter => _dustPerMeter;
}
