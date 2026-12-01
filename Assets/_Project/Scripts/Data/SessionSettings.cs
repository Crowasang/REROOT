using UnityEngine;

// 한 판(세션)의 규칙 수치
[CreateAssetMenu(fileName = "Session", menuName = "REROOT/Session Settings")]
public class SessionSettings : ScriptableObject
{
    [Tooltip("한 판의 기본 시간(초). Endurance 강화(SessionDuration)로만 늘어난다.")]
    [SerializeField] private float _baseDuration = 30f;
    [Tooltip("세션마다 깔 나무 종류")]
    [SerializeField] private TreeData _startTree;

    public float BaseDuration => _baseDuration;
    public TreeData StartTree => _startTree;
}
