using UnityEngine;

// 길을 여는 도끼(우클릭) 수치. 길이는 강화(StatType.GiantAxeLength)가 정하고, 0이면 잠겨 있다.
[CreateAssetMenu(fileName = "GiantAxeSettings", menuName = "REROOT/Giant Axe Settings")]
public class GiantAxeSettings : ScriptableObject
{
    [Header("판정(서버)")]
    [Tooltip("길의 기본 폭(m). 강화(GiantAxeWidth)가 넓힌다.")]
    [SerializeField, Min(0.5f)] private float _baseWidth = 4f;
    [Tooltip("다시 쓸 때까지(초)")]
    [SerializeField, Min(0f)] private float _cooldownSeconds = 10f;
    [Tooltip("내리찍은 뒤 길 끝까지 쓰러지는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.05f)] private float _shockSeconds = 0.35f;
    [Tooltip("네트워크 틱 한 번에 쓰러뜨리는 최대 나무 수")]
    [SerializeField, Min(1)] private int _maxFellsPerTick = 60;

    [Header("도끼 동작(모든 화면)")]
    [Tooltip("솟아올라 뒤로 젖히는 시간(초)")]
    [SerializeField, Min(0.05f)] private float _raiseSeconds = 0.38f;
    [Tooltip("내리찍는 시간(초)")]
    [SerializeField, Min(0.05f)] private float _slamSeconds = 0.16f;
    [Tooltip("박힌 채 멈춰 있는 시간(초)")]
    [SerializeField, Min(0f)] private float _holdSeconds = 0.7f;
    [Tooltip("사라지는 시간(초)")]
    [SerializeField, Min(0.05f)] private float _vanishSeconds = 0.25f;
    [Tooltip("솟아오른 도끼의 각도(도, 0 = 땅에 누움)")]
    [SerializeField, Range(10f, 90f)] private float _topDegrees = 32f;
    [Tooltip("내리찍기 전에 뒤로 더 젖히는 각도(도)")]
    [SerializeField, Range(0f, 45f)] private float _backDegrees = 10f;
    [Tooltip("도끼 길이 = 길의 이 비율")]
    [SerializeField, Range(0.05f, 1f)] private float _axeLengthShare = 0.4f;
    [SerializeField, Min(1f)] private float _minAxeLength = 10f;
    [Tooltip("더 크면 1인칭에서 자루만 보인다")]
    [SerializeField, Min(1f)] private float _maxAxeLength = 24f;
    [Tooltip("자루 끝이 쓴 사람보다 이만큼(m) 앞에 놓인다")]
    [SerializeField, Min(0f)] private float _pivotForward = 7f;
    [Tooltip("길에서 비껴 오른쪽에서 내려오는 각도(도). 0이면 뒤에서 자루만 보이고, 키우면 도끼 옆모습이 보인다. 날은 늘 길 한가운데에 박힌다.")]
    [SerializeField, Range(0f, 80f)] private float _sideDegrees = 38f;

    [Header("갈라진 땅·흙먼지(모든 화면)")]
    [Tooltip("정점 색(어두운 흙빛)에 곱한다")]
    [SerializeField] private Color _crackColor = Color.white;
    [Tooltip("갈라진 자국이 남아 있는 시간(초)")]
    [SerializeField, Min(0.1f)] private float _crackSeconds = 2.5f;
    [Tooltip("길 1m마다 나는 흙먼지 수")]
    [SerializeField, Min(0f)] private float _dustPerMeter = 2f;

    [Header("화면 흔들림(가까운 사람 화면)")]
    [Tooltip("쓴 자리에서 화면이 아래로 튕기는 각도(도). 멀미가 나지 않게 작게 둔다.")]
    [SerializeField, Min(0f)] private float _shakeDegrees = 0.8f;
    [SerializeField, Min(0.02f)] private float _shakeSeconds = 0.35f;
    [Tooltip("이 거리(m)에서 흔들림이 사라진다")]
    [SerializeField, Min(1f)] private float _shakeRange = 40f;

    public float BaseWidth => _baseWidth;
    public float CooldownSeconds => _cooldownSeconds;
    public float ShockSeconds => _shockSeconds;
    public int MaxFellsPerTick => _maxFellsPerTick;
    public float RaiseSeconds => _raiseSeconds;
    public float SlamSeconds => _slamSeconds;
    public float HoldSeconds => _holdSeconds;
    public float VanishSeconds => _vanishSeconds;
    // 누른 뒤 도끼가 땅에 박히기까지(초). 서버도 이만큼 기다렸다가 벤다.
    public float ImpactSeconds => _raiseSeconds + _slamSeconds;
    public float TopDegrees => _topDegrees;
    public float BackDegrees => _backDegrees;
    public float AxeLengthShare => _axeLengthShare;
    public float MinAxeLength => _minAxeLength;
    public float MaxAxeLength => _maxAxeLength;
    public float PivotForward => _pivotForward;
    public float SideDegrees => _sideDegrees;
    public Color CrackColor => _crackColor;
    public float CrackSeconds => _crackSeconds;
    public float DustPerMeter => _dustPerMeter;
    public float ShakeDegrees => _shakeDegrees;
    public float ShakeSeconds => _shakeSeconds;
    public float ShakeRange => _shakeRange;
}
