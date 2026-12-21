using UnityEngine;

// 숲 지도(M)와 숲 진행 알림의 수치.
[CreateAssetMenu(fileName = "ForestMapSettings", menuName = "REROOT/Forest Map Settings")]
public class ForestMapSettings : ScriptableObject
{
    [Header("알림")]
    [Tooltip("이 비율(%)을 넘을 때마다 화면 가운데에 알린다(10이면 10%, 20%, … 90%)")]
    [SerializeField, Range(1, 50)] private int _milestoneStepPercent = 10;

    [Header("지도")]
    [Tooltip("지도가 열려 있을 때 그림·표시를 새로 그리는 간격(초). 후반엔 1초에 수만 그루가 쓰러져 모아서 그린다.")]
    [SerializeField, Min(0.05f)] private float _refreshSeconds = 0.25f;
    [Tooltip("숲 가운데 근처의 서 있는 나무 색")]
    [SerializeField] private Color _standingNearColor = new(0.33f, 0.62f, 0.32f, 1f);
    [Tooltip("숲 끝(FarDistance)의 서 있는 나무 색(오염된 보라)")]
    [SerializeField] private Color _standingFarColor = new(0.45f, 0.27f, 0.55f, 1f);
    [Tooltip("쓰러진 자리 색(흙)")]
    [SerializeField] private Color _felledColor = new(0.55f, 0.42f, 0.28f, 1f);
    [Tooltip("이 거리(m)에서 서 있는 나무 색이 FarColor가 된다")]
    [SerializeField, Min(1f)] private float _farDistance = 1000f;

    public int MilestoneStepPercent => _milestoneStepPercent;
    public float RefreshSeconds => _refreshSeconds;
    public Color StandingNearColor => _standingNearColor;
    public Color StandingFarColor => _standingFarColor;
    public Color FelledColor => _felledColor;
    public float FarDistance => _farDistance;
}
