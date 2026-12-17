using UnityEngine;

// 일꾼(Crew) 숫자. 일꾼 수는 CrewCount 스탯, 효율은 CrewEfficiency 스탯(기본값이 여기 BaseEfficiency).
[CreateAssetMenu(fileName = "CrewSettings", menuName = "REROOT/Coop/Crew Settings")]
public class CrewSettings : ScriptableObject
{
    [Tooltip("일꾼 효율 기본값. 초당 피해 = 공격 속도 × 효율 × 피해. 시뮬레이터로 맞춘다.")]
    [SerializeField, Min(0.01f)] private float _baseEfficiency = 0.2f;

    [Tooltip("휘두르기 빠르기 = 공격 속도 × 이 비율(보이는 빠르기). 한 번의 피해는 효율 / 이 비율로 나눠 쌓아서 초당 피해는 효율대로다.")]
    [SerializeField, Range(0.05f, 1f)] private float _swingSpeedRatio = 0.5f;

    [Tooltip("나무 앞 이 거리(m)에서 멈춰 벤다.")]
    [SerializeField, Min(0.1f)] private float _chopDistance = 1.6f;

    [Tooltip("분쇄기 옆 자리에서 이 거리(m) 안에 오면 넣기 시작한다.")]
    [SerializeField, Min(0.1f)] private float _unloadDistance = 2f;

    [Tooltip("분쇄기(투입구) 둘레 시작·쉬기·넣기 자리 반지름(m). 일꾼마다 각도가 다르다.")]
    [SerializeField, Min(0.5f)] private float _grinderStandRadius = 3f;

    [Tooltip("나무를 찾을 때 처음 반지름(m). 못 찾으면 두 배씩 넓힌다.")]
    [SerializeField, Min(1f)] private float _searchStartRadius = 20f;

    [Tooltip("나무를 찾는 가장 큰 반지름(m). 숲 반지름보다 크게.")]
    [SerializeField, Min(1f)] private float _maxSearchRadius = 1500f;

    [Tooltip("일꾼 최대 수(고용 카드 수와 같게).")]
    [SerializeField, Min(0)] private int _maxCrew = 5;

    [Tooltip("일꾼이 도는 빠르기(도/초).")]
    [SerializeField, Min(1f)] private float _turnSpeedDegrees = 540f;

    public float BaseEfficiency => _baseEfficiency;
    public float SwingSpeedRatio => _swingSpeedRatio;
    public float ChopDistance => _chopDistance;
    public float UnloadDistance => _unloadDistance;
    public float GrinderStandRadius => _grinderStandRadius;
    public float SearchStartRadius => _searchStartRadius;
    public float MaxSearchRadius => _maxSearchRadius;
    public int MaxCrew => _maxCrew;
    public float TurnSpeedDegrees => _turnSpeedDegrees;
}
