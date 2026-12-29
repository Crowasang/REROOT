using UnityEngine;

// 숲 지도(M)의 수치.
[CreateAssetMenu(fileName = "ForestMapSettings", menuName = "REROOT/Forest Map Settings")]
public class ForestMapSettings : ScriptableObject
{
    [Header("지도")]
    [Tooltip("지도가 열려 있을 때 그림·표시를 새로 그리는 간격(초). 후반엔 1초에 수만 그루가 쓰러져 모아서 그린다.")]
    [SerializeField, Min(0.05f)] private float _refreshSeconds = 0.25f;
    [Tooltip("숲 가운데 근처의 서 있는 나무 색")]
    [SerializeField] private Color _standingNearColor = new(0.16f, 0.46f, 0.2f, 1f);
    [Tooltip("숲 끝(FarDistance)의 서 있는 나무 색(오염된 보라)")]
    [SerializeField] private Color _standingFarColor = new(0.45f, 0.27f, 0.55f, 1f);
    [Tooltip("쓰러진 자리 색(흙)")]
    [SerializeField] private Color _felledColor = new(0.9f, 0.8f, 0.58f, 1f);
    [Tooltip("이 거리(m)에서 서 있는 나무 색이 FarColor가 된다")]
    [SerializeField, Min(1f)] private float _farDistance = 1000f;

    [Tooltip("서 있는 나무마다 밝기를 이만큼까지 어둡게 섞는다(0 = 통짜 색). 확대했을 때 한 그루씩 보이게 한다.")]
    [SerializeField, Range(0f, 1f)] private float _treeShade = 0.45f;

    [Header("배율(처음에는 벤 자리 둘레만 크게, 벨수록 넓게)")]
    [Tooltip("열었을 때 보여 주는 가장 작은 반지름(m)")]
    [SerializeField, Min(5f)] private float _minViewRadius = 40f;
    [Tooltip("벤 자리 반지름에 곱하는 여백")]
    [SerializeField, Min(1f)] private float _viewMargin = 1.35f;
    [Tooltip("벤 나무 중 이 비율이 들어오는 반지름으로 배율을 정한다(멀리 한 줄로 벤 길은 뺀다)")]
    [SerializeField, Range(0.5f, 1f)] private float _clearedShare = 0.95f;
    [Tooltip("휠 한 칸에 바뀌는 배율")]
    [SerializeField, Min(1.01f)] private float _zoomStep = 1.3f;

    public float RefreshSeconds => _refreshSeconds;
    public Color StandingNearColor => _standingNearColor;
    public Color StandingFarColor => _standingFarColor;
    public Color FelledColor => _felledColor;
    public float FarDistance => _farDistance;
    public float TreeShade => _treeShade;
    public float MinViewRadius => _minViewRadius;
    public float ViewMargin => _viewMargin;
    public float ClearedShare => _clearedShare;
    public float ZoomStep => _zoomStep;
}
