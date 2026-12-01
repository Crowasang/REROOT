using UnityEngine;

// 한 판(세션)의 규칙 수치. 어느 스테이지에 들어갈지는 IStageService가 정한다.
[CreateAssetMenu(fileName = "Session", menuName = "REROOT/Session Settings")]
public class SessionSettings : ScriptableObject
{
    [Tooltip("한 판의 기본 시간(초). Endurance 강화(SessionDuration)로만 늘어난다.")]
    [SerializeField] private float _baseDuration = 30f;

    public float BaseDuration => _baseDuration;
}
