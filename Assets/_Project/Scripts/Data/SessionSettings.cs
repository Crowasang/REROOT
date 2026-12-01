using UnityEngine;

// 한 판(세션)의 규칙 수치
[CreateAssetMenu(fileName = "Session", menuName = "REROOT/Session Settings")]
public class SessionSettings : ScriptableObject
{
    [Tooltip("한 판의 기본 시간(초). Endurance 강화(SessionDuration)로만 늘어난다.")]
    [SerializeField] private float _baseDuration = 30f;
    [Tooltip("세션마다 깔 스테이지. 스테이지 선택이 생기면 처음 열려 있는 스테이지로만 쓴다.")]
    [SerializeField] private StageData _startStage;

    public float BaseDuration => _baseDuration;
    public StageData StartStage => _startStage;
}
