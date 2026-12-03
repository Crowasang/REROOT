using UnityEngine;

// 분쇄기 연출 수치(롤러·플라이휠 회전 속도와 가속·감속 시간).
[CreateAssetMenu(fileName = "GrinderEffect", menuName = "REROOT/Grinder Effect")]
public class GrinderEffectData : ScriptableObject
{
    [Tooltip("톱니 롤러 회전 속도(도/초). 두 롤러는 서로 반대로 돈다.")]
    [SerializeField, Min(0f)] private float _rollerDegreesPerSecond = 220f;
    [Tooltip("플라이휠 회전 속도(도/초)")]
    [SerializeField, Min(0f)] private float _flywheelDegreesPerSecond = 300f;
    [Tooltip("멈춘 상태에서 최고 속도까지 걸리는 시간(초)")]
    [SerializeField, Min(0f)] private float _spinUpSeconds = 0.6f;
    [Tooltip("최고 속도에서 멈출 때까지 걸리는 시간(초)")]
    [SerializeField, Min(0f)] private float _spinDownSeconds = 1.2f;

    public float RollerDegreesPerSecond => _rollerDegreesPerSecond;
    public float FlywheelDegreesPerSecond => _flywheelDegreesPerSecond;
    public float SpinUpSeconds => _spinUpSeconds;
    public float SpinDownSeconds => _spinDownSeconds;
}
