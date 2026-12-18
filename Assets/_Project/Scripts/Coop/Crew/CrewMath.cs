using UnityEngine;

// 일꾼 계산(순수). 휘두르기 간격, 판 상태별 일꾼 수, 일할 수 있는지.
public static class CrewMath
{
    // 공격 속도 × 효율이 이보다 작으면 이 값으로 본다(0으로 나누기 방지).
    private const float MIN_SWINGS_PER_SECOND = 0.01f;
    private const float CARRY_EPSILON = 0.0001f;

    /// <summary>휘두르기 간격(초) = 1 / (공격 속도 × 효율).</summary>
    public static float SwingInterval(float _attacksPerSecond, float _efficiency)
    {
        return 1f / Mathf.Max(MIN_SWINGS_PER_SECOND, _attacksPerSecond * _efficiency);
    }

    /// <summary>휘두르기 비율 = 기본 비율 × (효율 / 기본 효율). 작업 속도 강화(일꾼 도끼)는 휘두르기만 빠르게 한다.</summary>
    public static float SwingRatio(float _baseRatio, float _efficiency, float _baseEfficiency)
    {
        return _baseRatio * _efficiency / Mathf.Max(MIN_SWINGS_PER_SECOND, _baseEfficiency);
    }

    /// <summary>한 번 휘두를 때 치는 피해 몫 = 효율 / 휘두르기 비율. 휘두르기를 빠르게 보여도 초당 피해(공격 속도 × 효율 × 피해)는 그대로다.</summary>
    public static float DamageShare(float _efficiency, float _swingRatio)
    {
        return _efficiency / Mathf.Max(MIN_SWINGS_PER_SECOND, _swingRatio);
    }

    /// <summary>피해 × 몫을 _carry에 쌓고 정수만큼 꺼낸다(남은 소수는 다음 휘두르기로).</summary>
    public static int TakeDamage(int _damage, float _share, ref float _carry)
    {
        _carry += _damage * _share;
        // 0.1을 열 번 더해도 0.9999…가 되어 한 번을 잃지 않게 아주 조금 더 본다.
        int _whole = Mathf.FloorToInt(_carry + CARRY_EPSILON);
        _carry = Mathf.Max(0f, _carry - _whole);
        return _whole;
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

    /// <summary>
    /// 몸을 올릴 높이. 가장 낮은 발 뼈의 땅 위 높이(_lowestFoot)가 발바닥 기준 높이(_soleHeight)가 되도록
    /// 지금 올린 높이(_currentLift)를 그 차이만큼 바꾼다.
    /// </summary>
    public static float GroundLift(float _currentLift, float _lowestFoot, float _soleHeight)
    {
        return _currentLift + _soleHeight - _lowestFoot;
    }
}
