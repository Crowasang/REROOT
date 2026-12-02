using UnityEngine;

// 환생 조건과 보상 계산. 오브젝트를 만들지 않는 순수 계산.
public static class PrestigeRule
{
    /// <summary>prestigeCount번 환생한 뒤 다음 환생에 필요한 목재 = 기본값 × 배율^횟수(반올림).</summary>
    public static int RequiredWood(int _baseWood, float _growth, int _prestigeCount)
    {
        return Mathf.RoundToInt(_baseWood * Mathf.Pow(_growth, _prestigeCount));
    }

    /// <summary>정해진 스테이지를 열었고, 이번 회차에 번 목재가 필요량 이상이고, 최대 횟수에 닿지 않았으면 true.</summary>
    public static bool CanPrestige(bool _isStageReached, int _runWood, int _requiredWood, int _prestigeCount, int _maxPrestiges)
    {
        return _isStageReached && _prestigeCount < _maxPrestiges && _runWood >= _requiredWood;
    }

    /// <summary>공격력 배율 = 1 + 환생 횟수 × 환생당 보너스. 보너스 1이면 1회 ×2, 3회 ×4.</summary>
    public static float DamageMultiplier(int _prestigeCount, float _bonusPerPrestige)
    {
        return 1f + _prestigeCount * _bonusPerPrestige;
    }

    /// <summary>이번 환생으로 받는 씨앗 = 기본 + 지금까지 한 환생 횟수 × 추가분.</summary>
    public static int SeedsForPrestige(int _baseSeeds, int _extraPerPrestige, int _prestigeCountBefore)
    {
        return _baseSeeds + _prestigeCountBefore * _extraPerPrestige;
    }

    /// <summary>환생 조건 목록에서 쓸 칸. 횟수 순서대로 쓰고, 목록을 넘으면 마지막 칸. 목록이 비면 -1.</summary>
    public static int RequiredUnlockIndex(int _prestigeCount, int _unlockCount)
    {
        return _unlockCount <= 0 ? -1 : Mathf.Min(_prestigeCount, _unlockCount - 1);
    }
}
