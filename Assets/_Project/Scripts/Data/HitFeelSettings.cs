using UnityEngine;

// 도끼가 나무에 닿을 때의 손맛 수치. 멈칫은 내 화면에만, 맞은 나무의 번쩍임·흔들림은 모든 화면에 적용된다.
[CreateAssetMenu(fileName = "HitFeelSettings", menuName = "REROOT/Hit Feel Settings")]
public class HitFeelSettings : ScriptableObject
{
    [Header("멈칫(도끼가 박히는 느낌)")]
    [Tooltip("맞는 순간 팔과 도끼가 멈추는 시간(초)")]
    [SerializeField, Min(0f)] private float _hitStopSeconds = 0.05f;
    [Tooltip("휘두르기 한 번 시간 중 멈칫이 차지할 수 있는 최대 비율(공격이 빨라지면 짧아진다)")]
    [SerializeField, Range(0f, 0.5f)] private float _hitStopMaxRatio = 0.12f;

    [Header("맞은 나무(아직 서 있을 때)")]
    [Tooltip("맞는 순간 덮는 색. 범위 공격으로 몇 그루가 맞았는지 보이게 한다.")]
    [SerializeField] private Color _treeFlashColor = new(1f, 0.86f, 0.62f);
    [Tooltip("맞는 순간 번쩍임 세기(0~1). 1이면 나무가 완전히 그 색이 된다.")]
    [SerializeField, Range(0f, 1f)] private float _treeFlashStrength = 0.3f;
    [Tooltip("번쩍임이 원래 색으로 돌아오는 시간(초)")]
    [SerializeField, Min(0f)] private float _treeFlashSeconds = 0.15f;
    [Tooltip("흔들리는 시간(초)")]
    [SerializeField, Min(0f)] private float _treeShakeSeconds = 0.15f;
    [Tooltip("흔들리는 거리(m)")]
    [SerializeField, Min(0f)] private float _treeShakeDistance = 0.3f;

    public Color TreeFlashColor => _treeFlashColor;
    public float TreeFlashStrength => _treeFlashStrength;
    public float TreeFlashSeconds => _treeFlashSeconds;
    public float TreeShakeSeconds => _treeShakeSeconds;
    public float TreeShakeDistance => _treeShakeDistance;
    public float HitStopSeconds => _hitStopSeconds;
    public float HitStopMaxRatio => _hitStopMaxRatio;
}
