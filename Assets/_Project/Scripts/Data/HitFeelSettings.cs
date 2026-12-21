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

    [Header("화면 튕김")]
    [Tooltip("안 쓰러진 타격에 화면이 아래로 튕기는 각도(도)")]
    [SerializeField, Min(0f)] private float _hitKickDegrees = 0.45f;
    [Tooltip("한 그루를 쓰러뜨렸을 때 튕기는 각도(도)")]
    [SerializeField, Min(0f)] private float _fellKickDegrees = 0.9f;
    [Tooltip("한 번에 많이 쓰러뜨려도 넘지 않는 각도(도). 멀미가 나지 않게 작게 둔다.")]
    [SerializeField, Min(0f)] private float _maxKickDegrees = 2f;
    [Tooltip("튕김이 제자리로 돌아오는 시간(초)")]
    [SerializeField, Min(0.02f)] private float _kickSeconds = 0.16f;

    public float HitStopSeconds => _hitStopSeconds;
    public float HitStopMaxRatio => _hitStopMaxRatio;
    public float HitKickDegrees => _hitKickDegrees;
    public float FellKickDegrees => _fellKickDegrees;
    public float MaxKickDegrees => _maxKickDegrees;
    public float KickSeconds => _kickSeconds;
}
