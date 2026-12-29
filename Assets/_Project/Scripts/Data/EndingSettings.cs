using UnityEngine;

// 엔딩 연출 숫자(시간표, 자리, 카메라). 세계수가 쓰러지는 7초쯤 + 씨앗 심기 20초쯤. 쓰러지는 장면의 카메라는 WorldTreeSettings에 있다.
[CreateAssetMenu(fileName = "EndingSettings", menuName = "REROOT/Ending Settings")]
public class EndingSettings : ScriptableObject
{
    [Header("시간표(초)")]
    [Tooltip("마지막 한 방 뒤 세계수의 금이 하얗게 밝아지는 시간(아직 1인칭)")]
    [SerializeField, Min(0f)] private float _glowSeconds = 1.2f;
    [Tooltip("세계수가 기울어 땅에 닿기까지 걸리는 시간")]
    [SerializeField, Min(0.1f)] private float _toppleSeconds = 4.6f;
    [Tooltip("땅에 부딪힌 뒤 먼지가 퍼지는 시간(이 뒤에 화면이 까매진다)")]
    [SerializeField, Min(0f)] private float _impactSeconds = 1.9f;
    [Tooltip("화면이 까매지는 시간")]
    [SerializeField, Min(0f)] private float _fadeOutSeconds = 0.8f;
    [Tooltip("까만 화면으로 머무는 시간(이때 모두를 분쇄기 옆으로 옮긴다)")]
    [SerializeField, Min(0f)] private float _blackSeconds = 0.6f;
    [Tooltip("다시 밝아지는 시간")]
    [SerializeField, Min(0f)] private float _fadeInSeconds = 0.8f;
    [Tooltip("심는 사람이 걸어오는 시간")]
    [SerializeField, Min(0.1f)] private float _walkSeconds = 2.5f;
    [Tooltip("쪼그려 심는 시간(Clip_Plant 한 번)")]
    [SerializeField, Min(0.1f)] private float _plantSeconds = 3.2f;
    [Tooltip("심는 동작 중 씨앗을 땅에 내려놓는 순간(0~1)")]
    [SerializeField, Range(0f, 1f)] private float _plantMoment = 0.4f;
    [Tooltip("심기 단계에서 무릎이 땅에 닿아 도끼를 옆에 내려놓는 시점(0~1, 씨앗 놓는 시점보다 앞)")]
    [SerializeField, Range(0f, 1f)] private float _axeDownMoment = 0.26f;
    [Tooltip("싹이 자라는 시간")]
    [SerializeField, Min(0.1f)] private float _sproutSeconds = 2f;
    [Tooltip("카메라가 빠지며 초록 물결이 숲 끝까지 번지는 시간")]
    [SerializeField, Min(0.1f)] private float _ringSeconds = 9f;
    [Tooltip("다 번진 뒤 엔딩 창 전까지 머무는 시간")]
    [SerializeField, Min(0f)] private float _holdSeconds = 1.5f;
    [Tooltip("크레딧(만든 사람·출처)이 아래에서 위로 올라가는 시간(초). 모두 ESC를 누르면 더 일찍 끝난다")]
    [SerializeField, Min(1f)] private float _creditsSeconds = 60f;
    [Tooltip("크레딧 끝에 마지막 줄(Thanks for playing)이 화면 가운데 머무는 시간(초). 크레딧 시간 안에 든다")]
    [SerializeField, Min(0f)] private float _creditsHoldSeconds = 6f;

    [Header("자리(m)")]
    [Tooltip("심는 자리: 분쇄기 정면 방향으로 이만큼")]
    [SerializeField] private float _plantForward = 4f;
    [Tooltip("심는 자리: 분쇄기 오른쪽으로 이만큼")]
    [SerializeField] private float _plantSide = 7f;
    [Tooltip("심는 사람이 걸어오는 거리")]
    [SerializeField, Min(0.5f)] private float _walkDistance = 1.6f;
    [Tooltip("심는 사람이 서는 곳에서 씨앗 자리까지 앞으로(꿇어 앉은 오른손이 땅에 닿는 곳). REROOT/Coop/Build Plant Clip이 클립에서 재서 넣는다")]
    [SerializeField, Min(0.1f)] private float _planterStandOff = 0.6f;
    [Tooltip("심는 사람이 서는 곳에서 씨앗 자리까지 오른쪽으로(오른손이 오른무릎 바깥을 짚는다). Build Plant Clip이 재서 넣는다")]
    [SerializeField] private float _planterStandSide;
    [Tooltip("심는 사람이 무릎 꿇을 때 도끼를 내려놓는 곳: 심는 자리 앞(꿇는 곳) 오른쪽으로 이만큼")]
    [SerializeField, Min(0f)] private float _groundAxeSide = 0.8f;
    [Tooltip("지켜보는 사람이 심는 자리에서 떨어진 거리")]
    [SerializeField, Min(1f)] private float _watcherRadius = 3f;
    [Tooltip("지켜보는 사람 자리 각도(도, 카메라 반대쪽 기준 좌우). 앞에서부터 차례로 쓴다.")]
    [SerializeField] private float[] _watcherAngles = { -40f, 40f, -75f, 75f };

    [Header("카메라")]
    [Tooltip("처음 카메라: 심는 자리 앞(정면 방향)으로 이만큼")]
    [SerializeField] private float _cameraStartBack = 9f;
    [Tooltip("처음 카메라 높이")]
    [SerializeField] private float _cameraStartHeight = 2.5f;
    [Tooltip("처음 카메라가 보는 높이(심는 자리 위)")]
    [SerializeField] private float _cameraLookHeight = 0.8f;
    [Tooltip("끝 카메라: 심는 자리 앞으로 이만큼")]
    [SerializeField] private float _cameraEndBack = 25f;
    [Tooltip("끝 카메라 높이")]
    [SerializeField] private float _cameraEndHeight = 30f;
    [Tooltip("끝 카메라가 보는 곳: 심는 자리에서 세계수 쪽(정면 반대)으로 이만큼")]
    [SerializeField] private float _cameraEndLookAhead = 120f;

    public float GlowSeconds => _glowSeconds;
    public float ToppleSeconds => _toppleSeconds;
    public float ImpactSeconds => _impactSeconds;
    public float FadeOutSeconds => _fadeOutSeconds;
    public float BlackSeconds => _blackSeconds;
    public float FadeInSeconds => _fadeInSeconds;
    public float WalkSeconds => _walkSeconds;
    public float PlantSeconds => _plantSeconds;
    public float PlantMoment => _plantMoment;
    public float AxeDownMoment => _axeDownMoment;
    public float SproutSeconds => _sproutSeconds;
    public float RingSeconds => _ringSeconds;
    public float HoldSeconds => _holdSeconds;
    public float CreditsSeconds => _creditsSeconds;
    public float CreditsHoldSeconds => _creditsHoldSeconds;
    public float PlantForward => _plantForward;
    public float PlantSide => _plantSide;
    public float GroundAxeSide => _groundAxeSide;
    public float WalkDistance => _walkDistance;
    public float PlanterStandOff => _planterStandOff;
    public float PlanterStandSide => _planterStandSide;
    public float WatcherRadius => _watcherRadius;
    public float[] WatcherAngles => _watcherAngles;
    public float CameraStartBack => _cameraStartBack;
    public float CameraStartHeight => _cameraStartHeight;
    public float CameraLookHeight => _cameraLookHeight;
    public float CameraEndBack => _cameraEndBack;
    public float CameraEndHeight => _cameraEndHeight;
    public float CameraEndLookAhead => _cameraEndLookAhead;
}
