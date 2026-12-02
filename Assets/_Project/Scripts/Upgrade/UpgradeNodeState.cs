// 강화 화면에서 노드 하나가 보이는 모습
public enum UpgradeNodeState
{
    Hidden,
    Affordable,
    TooExpensive,
    Owned,
    Maxed,

    // 선행 강화는 샀지만 환생 횟수가 모자라 아직 살 수 없다.
    NeedsPrestige,
}
