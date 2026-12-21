using UnityEngine;

// 세계수와 둘레 보라 안개, 안개 경계 알림 숫자.
[CreateAssetMenu(fileName = "WorldTreeSettings", menuName = "REROOT/World Tree Settings")]
public class WorldTreeSettings : ScriptableObject
{
    [Tooltip("세계수 높이(m). 시작 자리(약 1.4km)에서 숲 위로 보이게 수백 m.")]
    [SerializeField, Min(1f)] private float _height = 300f;

    [Tooltip("보라 안개 덩어리 반지름(m). 숲 북쪽 끝에서 세계수까지 거리이기도 하다.")]
    [SerializeField, Min(1f)] private float _mistRadius = 150f;

    [Tooltip("세계수·안개가 보통 안개를 받는 정도(0~1). 작을수록 멀리서도 또렷하다.")]
    [SerializeField, Range(0f, 1f)] private float _fogScale = 0.35f;

    [Tooltip("안개 경계에서 이만큼(m) 안으로 오면 '숲을 다 베야 들어갈 수 있다' 알림.")]
    [SerializeField, Min(0f)] private float _warnDistance = 40f;

    [Tooltip("내 플레이어가 안개 경계에 왔는지 확인하는 간격(초).")]
    [SerializeField, Min(0.05f)] private float _checkSeconds = 0.25f;

    [Tooltip("보라 안개 색(알파 = 짙기).")]
    [SerializeField] private Color _mistColor = new(0.45f, 0.2f, 0.65f, 0.75f);

    [Tooltip("먼 안개 기둥 반지름(m). 보기만 하는 안개로, 벽·세계수 구역(안개 반지름)과는 상관없다.")]
    [SerializeField, Min(1f)] private float _farMistRadius = 160f;

    [Tooltip("먼 안개 기둥 높이(m). 세계수보다 높아 시작 자리에서도 숲 위로 '저기가 목표'로 보인다.")]
    [SerializeField, Min(1f)] private float _farMistHeight = 700f;

    [Tooltip("먼 안개 기둥 색(알파 = 짙기). 하늘에서 눈에 띄게 짙은 보라.")]
    [SerializeField] private Color _farMistColor = new(0.3f, 0.1f, 0.45f, 0.92f);

    [Tooltip("먼 안개 기둥 가장자리가 옅어지는 정도(셰이더 _EdgeSoftness). 작을수록 기둥이 꽉 차 보인다.")]
    [SerializeField, Range(0.1f, 4f)] private float _farMistEdgeSoftness = 0.6f;

    [Tooltip("먼 안개 기둥이 보통 안개를 받는 정도(0~1). 작을수록 멀리서도 짙게 보인다.")]
    [SerializeField, Range(0f, 1f)] private float _farMistFogScale = 0.12f;

    [Tooltip("세계수를 땅에 묻는 깊이(m). 모델 뿌리가 떠 있어 묻어야 땅에 닿는다.")]
    [SerializeField, Min(0f)] private float _sinkDepth = 25f;
    [Tooltip("빛나는 표시(씬 WorldTree/Mark, 정면 눈높이 몸통) 중심에서 이 거리 + 타격 범위 안을 쳐야 맞는다(m). 씬 세계수 땅·둘레 벽은 안개 반지름 150m에 맞춰 놓았다.")]
    [SerializeField, Min(0.1f)] private float _markRadius = 3f;
    [Tooltip("세계수가 쓰러지는 데 필요한 사람당 타격 수(접속 인원 × 이 값).")]
    [SerializeField, Min(1)] private int _hitsPerPlayer = 10;
    [Tooltip("맞을 때 세계수가 흔들리는 각도(도).")]
    [SerializeField, Min(0f)] private float _shakeDegrees = 0.6f;
    [Tooltip("맞을 때 흔들리는 시간(초).")]
    [SerializeField, Min(0.05f)] private float _shakeSeconds = 0.35f;

    public float Height => _height;
    public float MistRadius => _mistRadius;
    public float FogScale => _fogScale;
    public float WarnDistance => _warnDistance;
    public float CheckSeconds => _checkSeconds;
    public float SinkDepth => _sinkDepth;
    public float MarkRadius => _markRadius;
    public int HitsPerPlayer => _hitsPerPlayer;
    public float ShakeDegrees => _shakeDegrees;
    public float ShakeSeconds => _shakeSeconds;
    public Color MistColor => _mistColor;
    public float FarMistRadius => _farMistRadius;
    public float FarMistHeight => _farMistHeight;
    public Color FarMistColor => _farMistColor;
    public float FarMistFogScale => _farMistFogScale;
    public float FarMistEdgeSoftness => _farMistEdgeSoftness;
}
