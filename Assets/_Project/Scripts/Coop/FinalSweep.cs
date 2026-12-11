using UnityEngine;

// 마지막 강화(다른 목재 강화를 다 사야 열림) 규칙. 사면 목재가 가방 대신 분쇄기로 바로 가고(WoodToGrinder 스탯),
// 한 번 휘두를 때 파편으로 넘어가는 나무 한도(SplinterMaxHits 스탯)가 풀려 남은 숲을 확 쓸어 벤다.
public static class FinalSweep
{
    public static bool SendsWoodToGrinder(float _woodToGrinder) => _woodToGrinder >= 1f;

    // 가방이 가득 차면 타격을 무시한다. 목재가 분쇄기로 바로 가면 가방이 막을 이유가 없다.
    public static bool BlocksSwing(bool _bagFull, float _woodToGrinder) => _bagFull && !SendsWoodToGrinder(_woodToGrinder);

    public static int MaxHits(float _evaluated) => Mathf.Max(1, Mathf.RoundToInt(_evaluated));
}
