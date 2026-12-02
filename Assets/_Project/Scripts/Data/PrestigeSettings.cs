using UnityEngine;

// 환생 규칙 수치. 조건 = 이번 회차에 번 목재가 기본값 × 배율^지금까지 한 환생 횟수 이상.
[CreateAssetMenu(fileName = "Prestige", menuName = "REROOT/Prestige Settings")]
public class PrestigeSettings : ScriptableObject
{
    [Tooltip("첫 환생에 필요한, 이번 회차에 번 목재")]
    [SerializeField, Min(1)] private int _baseRequiredWood = 5000;
    [Tooltip("환생할 때마다 필요 목재에 곱하는 값")]
    [SerializeField, Min(1f)] private float _requiredGrowth = 1.5f;
    [Tooltip("최대 환생 횟수")]
    [SerializeField, Min(1)] private int _maxPrestiges = 4;
    [Tooltip("환생 한 번에 얻는 세계수의 씨앗")]
    [SerializeField, Min(1)] private int _seedsPerPrestige = 1;
    [Tooltip("이 강화를 사야(그 스테이지를 열어야) 환생할 수 있다. 비우면 조건 없음.")]
    [SerializeField] private UpgradeData _requiredUnlock;

    public int BaseRequiredWood => _baseRequiredWood;
    public float RequiredGrowth => _requiredGrowth;
    public int MaxPrestiges => _maxPrestiges;
    public int SeedsPerPrestige => _seedsPerPrestige;
    public UpgradeData RequiredUnlock => _requiredUnlock;
}
