using UnityEngine;

// 환생 규칙 수치. 조건 = 환생 횟수에 맞는 스테이지를 열었고, 이번 회차에 번 목재가 기본값 × 배율^지금까지 한 환생 횟수 이상.
[CreateAssetMenu(fileName = "Prestige", menuName = "REROOT/Prestige Settings")]
public class PrestigeSettings : ScriptableObject
{
    [Tooltip("첫 환생에 필요한, 이번 회차에 번 목재")]
    [SerializeField, Min(0)] private int _baseRequiredWood = 5000;
    [Tooltip("환생할 때마다 필요 목재에 곱하는 값")]
    [SerializeField, Min(1f)] private float _requiredGrowth = 1.5f;
    [Tooltip("최대 환생 횟수")]
    [SerializeField, Min(1)] private int _maxPrestiges = 4;

    [Header("보상")]
    [Tooltip("첫 환생에 얻는 세계수의 씨앗")]
    [SerializeField, Min(1)] private int _seedsPerPrestige = 1;
    [Tooltip("환생할 때마다 씨앗을 이만큼 더 준다. 1이면 1회 1개, 2회 2개, 3회 3개.")]
    [SerializeField, Min(0)] private int _extraSeedsPerPrestige = 0;
    [Tooltip("환생 한 번마다 공격력 배율에 더하는 값. 1이면 1회 ×2, 2회 ×3, 3회 ×4.")]
    [SerializeField, Min(0f)] private float _damageBonusPerPrestige = 1f;

    [Header("스테이지 조건")]
    [Tooltip("환생 횟수별로 사야(그 스테이지를 열어야) 환생할 수 있는 강화. 0회 → 첫 칸, 1회 → 둘째 칸…, 넘치면 마지막 칸. 비우면 조건 없음.")]
    [SerializeField] private UpgradeData[] _requiredUnlocks;

    public int BaseRequiredWood => _baseRequiredWood;
    public float RequiredGrowth => _requiredGrowth;
    public int MaxPrestiges => _maxPrestiges;
    public int SeedsPerPrestige => _seedsPerPrestige;
    public int ExtraSeedsPerPrestige => _extraSeedsPerPrestige;
    public float DamageBonusPerPrestige => _damageBonusPerPrestige;

    /// <summary>prestigeCount번 환생한 뒤 다음 환생에 필요한 해금 강화. 조건이 없으면 null.</summary>
    public UpgradeData GetRequiredUnlock(int _prestigeCount)
    {
        int _index = PrestigeRule.RequiredUnlockIndex(_prestigeCount, _requiredUnlocks?.Length ?? 0);
        return _index < 0 ? null : _requiredUnlocks[_index];
    }
}
