// 강화로 바뀌는 수치의 종류. 새 수치를 강화하고 싶으면 값을 추가하고, 그 수치를 쓰는 곳에서
// IStatService.Evaluate(StatType.새값, 기본값)으로 최종값을 받으면 된다.
public enum StatType
{
    MoveSpeed,
    AttackDamage,
    AttacksPerSecond,
    AttackRadius,
    AttackReach,
    SessionDuration,
    // 사용 안 함(나무당 시간 보너스는 없앴다). 강화 데이터가 번호로 저장하므로 지우지 않고 자리만 남긴다.
    TreeBonusTime,
    WoodGain,
    // 치명타 확률(0~1). 강화 데이터가 번호로 저장하므로 새 값은 항상 맨 뒤에 붙인다.
    CritChance,
    // 휘두를 때 도끼를 날릴 확률(0~1). 환생 영구 강화.
    AxeThrowChance,
    // 휘두를 때 번개가 떨어질 확률(0~1). 환생 영구 강화.
    LightningChance,
    // 번개를 맞은 나무마다 옆 나무로 튀는 횟수(소수점은 버린다). 환생 영구 강화 Lightning 2단계.
    LightningChains,
    // 환생 스킬창에서 Continue를 누를 때 받는 목재. 환생 영구 강화 Head Start.
    StartingWood,
}
