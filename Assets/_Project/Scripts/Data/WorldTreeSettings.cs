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

    [Tooltip("세계수 가운데 보라 빛기둥 반지름(m). 얇게 보기만 하는 표시로, 벽·세계수 구역과는 상관없다.")]
    [SerializeField, Min(1f)] private float _beamRadius = 9f;

    [Tooltip("빛기둥이 위로 옅어져 사라지는 높이(m). 세계수보다 높아 시작 자리에서도 숲 위로 '저기가 목표'로 보인다.")]
    [SerializeField, Min(1f)] private float _beamHeight = 1000f;

    [Tooltip("빛기둥 색(HDR, 1보다 크면 블룸으로 빛남; 알파 = 짙기).")]
    [SerializeField, ColorUsage(true, true)] private Color _beamColor = new(1.6f, 0.6f, 2.6f, 0.9f);

    [Tooltip("빛기둥 가장자리가 옅어지는 정도(셰이더 _EdgeSoftness). 클수록 가운데만 밝은 가는 빛.")]
    [SerializeField, Range(0.1f, 4f)] private float _beamEdgeSoftness = 2f;

    [Tooltip("빛기둥이 보통 안개를 받는 정도(0~1). 작을수록 멀리서도 또렷하다.")]
    [SerializeField, Range(0f, 1f)] private float _beamFogScale = 0.05f;

    [Tooltip("세계수를 땅에 묻는 깊이(m). 모델 뿌리가 떠 있어 묻어야 땅에 닿는다.")]
    [SerializeField, Min(0f)] private float _sinkDepth = 25f;
    [Tooltip("기본 사거리 끝에서 이만큼(m) 더 앞까지 몸통·뿌리에 닿으면 맞는다. 뿌리가 비스듬해 바짝 붙어도 몸통이 조금 떨어져 있어서 둔다.")]
    [SerializeField, Min(0f)] private float _hitReach = 2.5f;
    [Tooltip("세계수가 쓰러지는 데 필요한 사람당 타격 수(접속 인원 × 이 값).")]
    [SerializeField, Min(1)] private int _hitsPerPlayer = 10;
    [Tooltip("맞을 때 세계수가 흔들리는 각도(도).")]
    [SerializeField, Min(0f)] private float _shakeDegrees = 0.6f;
    [Tooltip("맞을 때 흔들리는 시간(초).")]
    [SerializeField, Min(0.05f)] private float _shakeSeconds = 0.35f;

    [Header("나무껍질(가까이서 보이는 결)")]
    [Tooltip("반복되는 껍질 결(R 높이, GB 기울기). 세계수가 300m라 모델 텍스처만으로는 가까이서 뭉개진다.")]
    [SerializeField] private Texture2D _barkMap;
    [Tooltip("껍질 결 한 장이 덮는 크기(m).")]
    [SerializeField, Min(0.1f)] private float _barkTile = 9f;
    [Tooltip("결의 밝고 어두운 차이(0 = 없음).")]
    [SerializeField, Range(0f, 1f)] private float _barkStrength = 0.75f;
    [Tooltip("결이 울퉁불퉁해 보이는 정도.")]
    [SerializeField, Range(0f, 2f)] private float _barkBump = 0.7f;
    [Tooltip("껍질 색에 곱하는 밝기(원래 텍스처가 어둡다).")]
    [SerializeField, Range(0.5f, 3f)] private float _barkBrightness = 1.65f;

    [Header("금과 잎")]
    [Tooltip("금 그림: 가로 = 나무 둘레 한 바퀴, 세로 = 땅에서 CrackHeight까지. R 금까지 거리, G 닿는 때, B 굵기.")]
    [SerializeField] private Texture2D _crackMap;
    [Tooltip("금이 다 뻗었을 때 닿는 높이(m).")]
    [SerializeField, Min(1f)] private float _crackHeight = 150f;
    [ColorUsage(false, true)]
    [Tooltip("칠 때 뻗는 금 색(오염된 보라 빛, 1보다 크면 번진다).")]
    [SerializeField] private Color _crackColor = new(1.9f, 0.65f, 3.1f);
    [ColorUsage(false, true)]
    [Tooltip("마지막 한 방 뒤 밝아진 금 색.")]
    [SerializeField] private Color _crackGlowColor = new(3.4f, 3.1f, 3.8f);
    [Tooltip("칠 때 머리 위에서 떨어지는 잎(REROOT/Coop/Build World Tree Effects)")]
    [SerializeField] private ParticleSystem _leafPrefab;
    [Tooltip("쓰러질 때 나는 큰 먼지(REROOT/Coop/Build World Tree Effects)")]
    [SerializeField] private ParticleSystem _dustPrefab;
    [Tooltip("맞을 때마다 금이 다음 자리까지 뻗는 시간(초).")]
    [SerializeField, Min(0f)] private float _crackSeconds = 0.5f;
    [Tooltip("금이 이만큼(0~1) 뻗으면 칠 때마다 잎이 떨어지고 삐걱거린다.")]
    [SerializeField, Range(0f, 1f)] private float _creakFrom = 0.5f;

    [Header("뿌리 테두리(벨 수 있을 때, 가까이에서만)")]
    [ColorUsage(false, true)]
    [Tooltip("뿌리와 땅의 경계에 그리는 빛 색(1보다 크면 번진다). 땅·금이 보라라 따뜻한 색으로 갈라 보인다.")]
    [SerializeField] private Color _outlineColor = new(1.9f, 1.25f, 0.4f);
    [Tooltip("땅과 만나는 선의 굵기(m).")]
    [SerializeField, Min(0.01f)] private float _outlineWidth = 0.14f;
    [Tooltip("이 거리(m)보다 가까우면 다 보인다.")]
    [SerializeField, Min(0f)] private float _outlineNear = 12f;
    [Tooltip("이 거리(m)부터는 보이지 않는다(계산도 안 한다).")]
    [SerializeField, Min(0.1f)] private float _outlineFar = 26f;

    [Header("쓰러지는 장면(시간은 EndingSettings)")]
    [Tooltip("줄기가 꺾이는 높이(땅에서, m). 이 아래 밑동과 뿌리는 남는다.")]
    [SerializeField, Min(0f)] private float _cutHeight = 13f;
    [Tooltip("꺾인 줄기가 걸려 도는 자리(나무 가운데에서 쓰러지는 쪽으로, m).")]
    [SerializeField, Min(0f)] private float _hingeDistance = 34f;
    [Tooltip("가운데에서 이보다 멀고(m) RootHeight보다 낮으면 휘어 올라온 뿌리로 보고 남긴다.")]
    [SerializeField, Min(0f)] private float _rootRadius = 80f;
    [Tooltip("휘어 올라온 뿌리의 가장 높은 곳(땅에서, m).")]
    [SerializeField, Min(0f)] private float _rootHeight = 70f;
    [Tooltip("다 쓰러졌을 때 기운 각도(도). 가지가 땅에 닿는 만큼. 까만 화면에서 세계수를 치운다.")]
    [SerializeField, Range(0f, 90f)] private float _fallDegrees = 75f;
    [Tooltip("쓰러지는 장면에서 세계수가 안개를 받는 정도(0~1). 멀리서 찍어도 색이 또렷하게 평소보다 작다.")]
    [SerializeField, Range(0f, 1f)] private float _fallFogScale = 0.12f;
    [Tooltip("카메라가 처음 서는 거리(세계수 가운데에서, m).")]
    [SerializeField, Min(1f)] private float _cameraStartDistance = 118f;
    [Tooltip("카메라가 뒤로 빠져 멈추는 거리(m). 세계수 땅 반지름(160m)을 넘으면 땅 끝이 보인다.")]
    [SerializeField, Min(1f)] private float _cameraEndDistance = 158f;
    [Tooltip("카메라 높이(m).")]
    [SerializeField, Min(0.5f)] private float _cameraHeight = 5f;
    [Tooltip("카메라 화각(도).")]
    [SerializeField, Range(20f, 100f)] private float _cameraFov = 76f;
    [Tooltip("서 있을 때 카메라가 보는 높이(m).")]
    [SerializeField] private float _lookHeight = 92f;
    [Tooltip("다 쓰러졌을 때 카메라가 보는 높이(m).")]
    [SerializeField] private float _lookFallenHeight = 62f;
    [Tooltip("다 쓰러졌을 때 카메라가 쓰러진 쪽으로 돌아보는 거리(m).")]
    [SerializeField] private float _lookFallenSide = 55f;
    [Tooltip("땅에 부딪힐 때 카메라가 흔들리는 세기(도). 약하게 한 번만.")]
    [SerializeField, Min(0f)] private float _impactShakeDegrees = 0.7f;

    public float Height => _height;
    public float MistRadius => _mistRadius;
    public float FogScale => _fogScale;
    public float WarnDistance => _warnDistance;
    public float CheckSeconds => _checkSeconds;
    public float SinkDepth => _sinkDepth;
    public float HitReach => _hitReach;
    public int HitsPerPlayer => _hitsPerPlayer;
    public float ShakeDegrees => _shakeDegrees;
    public float ShakeSeconds => _shakeSeconds;
    public Texture2D BarkMap => _barkMap;
    public float BarkTile => _barkTile;
    public float BarkStrength => _barkStrength;
    public float BarkBump => _barkBump;
    public float BarkBrightness => _barkBrightness;
    public Texture2D CrackMap => _crackMap;
    public float CrackHeight => _crackHeight;
    public Color CrackColor => _crackColor;
    public Color CrackGlowColor => _crackGlowColor;
    public ParticleSystem LeafPrefab => _leafPrefab;
    public ParticleSystem DustPrefab => _dustPrefab;
    public Color OutlineColor => _outlineColor;
    public float OutlineWidth => _outlineWidth;
    public float OutlineNear => _outlineNear;
    public float OutlineFar => _outlineFar;
    public float CrackSeconds => _crackSeconds;
    public float CreakFrom => _creakFrom;
    public float CutHeight => _cutHeight;
    public float HingeDistance => _hingeDistance;
    public float RootRadius => _rootRadius;
    public float RootHeight => _rootHeight;
    public float FallDegrees => _fallDegrees;
    public float FallFogScale => _fallFogScale;
    public float CameraStartDistance => _cameraStartDistance;
    public float CameraEndDistance => _cameraEndDistance;
    public float CameraHeight => _cameraHeight;
    public float CameraFov => _cameraFov;
    public float LookHeight => _lookHeight;
    public float LookFallenHeight => _lookFallenHeight;
    public float LookFallenSide => _lookFallenSide;
    public float ImpactShakeDegrees => _impactShakeDegrees;
    public Color MistColor => _mistColor;
    public float BeamRadius => _beamRadius;
    public float BeamHeight => _beamHeight;
    public Color BeamColor => _beamColor;
    public float BeamFogScale => _beamFogScale;
    public float BeamEdgeSoftness => _beamEdgeSoftness;
}
