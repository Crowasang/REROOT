using UnityEngine;

// 협동 REROOT(팀 환생) 수치. 비용은 돈으로, 씨앗은 이번 판에 벤 나무 수로 정한다.
[CreateAssetMenu(fileName = "RerootSettings", menuName = "REROOT/Reroot Settings")]
public class RerootSettings : ScriptableObject
{
    [Tooltip("첫 REROOT 비용(돈)")]
    [SerializeField, Min(0)] private int _baseCost = 5000;
    [Tooltip("REROOT를 한 번 할 때마다 다음 비용에 곱하는 배율")]
    [SerializeField, Min(1f)] private float _costGrowth = 1.6f;
    [Tooltip("씨앗 1개를 받는 데 필요한, 이번 판에 벤 나무 수")]
    [SerializeField, Min(1)] private int _treesPerSeed = 10;

    public int BaseCost => _baseCost;
    public float CostGrowth => _costGrowth;
    public int TreesPerSeed => _treesPerSeed;
}
