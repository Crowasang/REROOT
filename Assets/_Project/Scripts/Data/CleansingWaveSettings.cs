using UnityEngine;

// 정화의 물결(R) 수치. 마지막 골드 강화를 사면 열리고, 초록 고리가 퍼지며 지나간 나무를 모두 쓰러뜨린다.
[CreateAssetMenu(fileName = "CleansingWaveSettings", menuName = "REROOT/Cleansing Wave Settings")]
public class CleansingWaveSettings : ScriptableObject
{
    [Header("판정(서버)")]
    [Tooltip("고리가 퍼지는 반경(m). 120m면 빈틈없는 숲에서 약 7,000그루")]
    [SerializeField, Min(1f)] private float _radius = 120f;
    [Tooltip("끝까지 퍼지는 시간(초)")]
    [SerializeField, Min(0.1f)] private float _expandSeconds = 1.8f;
    [Tooltip("다시 쓸 때까지(초)")]
    [SerializeField, Min(0f)] private float _cooldownSeconds = 20f;
    [Tooltip("네트워크 틱 한 번에 쓰러뜨리는 최대 나무 수. 넘치면 다음 틱으로 미뤄 화면이 멈칫하지 않게 한다.")]
    [SerializeField, Min(1)] private int _maxFellsPerTick = 200;

    [Header("고리(모든 화면)")]
    [Tooltip("눈부시지 않게 살짝 비치는 초록")]
    [SerializeField] private Color _ringColor = new(0.35f, 0.85f, 0.45f, 0.6f);
    [Tooltip("땅에 깔린 띠의 폭(m, 다 퍼졌을 때)")]
    [SerializeField, Min(0.1f)] private float _ringWidth = 3f;
    [Tooltip("땅에서 띄우는 높이(m)")]
    [SerializeField, Min(0f)] private float _ringHeight = 0.3f;
    [Tooltip("고리를 따라 서는 물결 벽 높이(m, 위로 갈수록 투명). 눈높이에서는 땅 띠만으로 잘 안 보여 세운다.")]
    [SerializeField, Min(0f)] private float _ringWallHeight = 2.5f;
    [Tooltip("퍼지는 시간의 마지막 이 비율 동안 사라진다")]
    [SerializeField, Range(0.05f, 1f)] private float _ringFadeRatio = 0.3f;

    public float Radius => _radius;
    public float ExpandSeconds => _expandSeconds;
    public float CooldownSeconds => _cooldownSeconds;
    public int MaxFellsPerTick => _maxFellsPerTick;
    public Color RingColor => _ringColor;
    public float RingWidth => _ringWidth;
    public float RingHeight => _ringHeight;
    public float RingWallHeight => _ringWallHeight;
    public float RingFadeRatio => _ringFadeRatio;
}
