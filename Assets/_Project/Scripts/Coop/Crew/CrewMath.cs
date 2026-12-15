using UnityEngine;

// 일꾼 계산(순수). 휘두르기 간격, 판 상태별 일꾼 수, 일할 수 있는지.
public static class CrewMath
{
    // 공격 속도 × 효율이 이보다 작으면 이 값으로 본다(0으로 나누기 방지).
    private const float MIN_SWINGS_PER_SECOND = 0.01f;

    /// <summary>휘두르기 간격(초) = 1 / (공격 속도 × 효율).</summary>
    public static float SwingInterval(float _attacksPerSecond, float _efficiency)
    {
        return 1f / Mathf.Max(MIN_SWINGS_PER_SECOND, _attacksPerSecond * _efficiency);
    }

    /// <summary>지금 있어야 할 일꾼 수. 벨 때(Playing)와 숲을 다 벤 뒤(Cleared)만 있고, 그 밖(연출·엔딩·REROOT 화면)에는 0.</summary>
    public static int ActiveCount(CoopRunState _state, float _crewCountStat, int _maxCrew)
    {
        if (_state != CoopRunState.Playing && _state != CoopRunState.Cleared)
        {
            return 0;
        }

        return Mathf.Clamp(Mathf.FloorToInt(_crewCountStat), 0, Mathf.Max(0, _maxCrew));
    }

    /// <summary>나무를 벨 수 있는지(벨 때만).</summary>
    public static bool CanWork(CoopRunState _state)
    {
        return _state == CoopRunState.Playing;
    }
}
