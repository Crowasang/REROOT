using UnityEngine;

// 환생 조건 계산. 오브젝트를 만들지 않는 순수 계산.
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
}
