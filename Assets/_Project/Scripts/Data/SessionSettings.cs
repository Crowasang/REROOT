using UnityEngine;

// 한 판(세션)의 규칙 수치. 어느 스테이지에 들어갈지는 IStageService가 정한다.
[CreateAssetMenu(fileName = "Session", menuName = "REROOT/Session Settings")]
public class SessionSettings : ScriptableObject
{
    [Tooltip("한 판의 기본 시간(초). Endurance 강화(SessionDuration)로만 늘어난다(최대 40초).")]
    [SerializeField] private float _baseDuration = 30f;
    [Tooltip("막판 몰아치기(Second Wind, Final Harvest)가 켜지는 마지막 시간(초)")]
    [SerializeField, Min(1f)] private float _finaleSeconds = 10f;

    public float BaseDuration => _baseDuration;
    public float FinaleSeconds => _finaleSeconds;
}
