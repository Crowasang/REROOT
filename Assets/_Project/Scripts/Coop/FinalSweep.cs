using UnityEngine;

// 가장 비싼 강화(정화의 물결, 선행 없이 골드만 모으면 산다)의 상시 규칙: 목재가 가방 대신 분쇄기로 바로 간다(WoodToGrinder 스탯).
// 숲을 쓸어버리는 힘은 R 스킬(PlayerCleansingWave)이 맡는다. MaxHits는 파편이 한 번에 넘기는 나무 한도를 정수로 맞춘다.
public static class FinalSweep
{
    public static bool SendsWoodToGrinder(float _woodToGrinder) => _woodToGrinder >= 1f;

    // 가방이 가득 차면 타격을 무시한다. 목재가 분쇄기로 바로 가면 가방이 막을 이유가 없다.
    public static bool BlocksSwing(bool _bagFull, float _woodToGrinder) => _bagFull && !SendsWoodToGrinder(_woodToGrinder);

    public static int MaxHits(float _evaluated) => Mathf.Max(1, Mathf.RoundToInt(_evaluated));
}
