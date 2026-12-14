using UnityEngine;

// 숲 정화 수치. 분쇄기(숲 가운데)에서 멀수록 짙은 보라, 벤 비율만큼 조금씩 연두로 돌아온다.
[CreateAssetMenu(fileName = "PurifySettings", menuName = "REROOT/Purify Settings")]
public class PurifySettings : ScriptableObject
{
    [Tooltip("오염된 색(보라). 원래 색의 밝기에 곱해 물들인다.")]
    [SerializeField] private Color _corruptColor = new(0.55f, 0.25f, 0.75f);
    [Tooltip("숲 가운데의 오염 정도(0~1). 가운데는 연두에 보라가 살짝.")]
    [SerializeField, Range(0f, 1f)] private float _nearCorruption = 0.25f;
    [Tooltip("이 거리(m)부터 오염이 가장 짙다.")]
    [SerializeField, Min(1f)] private float _farDistance = 1250f;
    [Tooltip("나무를 다 베었을 때의 정화 정도(0~1). 나머지는 엔딩 연출이 정화한다.")]
    [SerializeField, Range(0f, 1f)] private float _maxPurity = 0.35f;
    [Tooltip("엔딩 초록 원 가장자리가 부드럽게 바뀌는 너비(m)")]
    [SerializeField, Min(0.1f)] private float _ringEdge = 30f;
    [Tooltip("정화가 하나도 안 됐을 때의 안개색(보라빛)")]
    [SerializeField] private Color _corruptFogColor = new(0.42f, 0.33f, 0.52f);

    public Color CorruptColor => _corruptColor;
    public float NearCorruption => _nearCorruption;
    public float FarDistance => _farDistance;
    public float MaxPurity => _maxPurity;
    public float RingEdge => _ringEdge;
    public Color CorruptFogColor => _corruptFogColor;
}
