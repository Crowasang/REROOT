using UnityEngine;

// 내 도끼가 나무에 닿을 때의 손맛 수치. 내 화면에만 적용된다.
[CreateAssetMenu(fileName = "HitFeelSettings", menuName = "REROOT/Hit Feel Settings")]
public class HitFeelSettings : ScriptableObject
{
    [Header("멈칫(도끼가 박히는 느낌)")]
    [Tooltip("맞는 순간 팔과 도끼가 멈추는 시간(초)")]
    [SerializeField, Min(0f)] private float _hitStopSeconds = 0.05f;
    [Tooltip("휘두르기 한 번 시간 중 멈칫이 차지할 수 있는 최대 비율(공격이 빨라지면 짧아진다)")]
    [SerializeField, Range(0f, 0.5f)] private float _hitStopMaxRatio = 0.12f;

    public float HitStopSeconds => _hitStopSeconds;
    public float HitStopMaxRatio => _hitStopMaxRatio;
}
