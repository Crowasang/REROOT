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
    // 크게 베기 확률(0~1). 휘두르기마다 한 번 굴린다(BigSwing). 강화 데이터가 번호로 저장하므로 새 값은 항상 맨 뒤에 붙인다.
    CritChance,
    // 안 쓴다(확률로 날아가던 도끼 던지기는 길을 여는 도끼로 바뀌었다, GiantAxeLength). 에셋이 번호로 저장하므로 자리만 남긴다.
    AxeThrowChance,
    // 휘두를 때 번개가 떨어질 확률(0~1). 씨앗 강화로 연다.
    LightningChance,
    // 번개를 맞은 나무마다 옆 나무로 튀는 횟수(소수점은 버린다). 씨앗 강화 Lightning 2단계.
    LightningChains,
    // 옛 환생 시작 골드(Starting Funds). 환생이 없어져 지금은 쓰는 강화가 없다(번호를 지키려고 남김).
    StartingWood,
    // 크게 베기일 때 넓이 배율(기본 2). 맞은 대상의 피해에도 곱한다.
    CritMultiplier,
    // 쓰지 않음(나무가 한 방이라 두 번 치기를 없앴다). 값이 번호로 저장되므로 지우지 않는다.
    DoubleStrikeChance,
    // 휘두르기로 나무를 쓰러뜨리면 주변 나무도 이 확률로 같은 피해를 받는다(0.25 = 25%). Splinter.
    SplinterDamage,
    // 목재를 갈 때 골드를 두 배로 받을 확률(0~1). Lucky Lumberjack.
    DoubleGoldChance,
    // 세션 마지막 몇 초(SessionSettings.FinaleSeconds) 동안 공격력에 더하는 비율(0.25 = +25%). Second Wind.
    FinaleDamage,
    // 세션 마지막 몇 초 동안 벤 나무의 목재에 더하는 비율. Final Harvest.
    FinaleWood,
    // 협동: 가방에 담을 수 있는 목재 양. 기본값은 CoopSettings.BackpackCapacity.
    BackpackCapacity,
    // 협동: 분쇄기가 1초에 갈아 넣는 목재 양. 기본값은 CoopSettings.GrindWoodPerSecond.
    GrindSpeed,
    // 협동: 목재 1을 갈았을 때 받는 돈. 기본값은 CoopSettings.MoneyPerWood.
    MoneyPerWood,
    // 협동: 한 사람이 E로 분쇄기에 1초에 넣는 목재 양. 기본값은 CoopSettings.FeedWoodPerSecond. Rapid Feed(신속 투입).
    FeedSpeed,
    // 쓰지 않음(분쇄기 투입구 제한을 없앴다). 값이 번호로 저장되므로 지우지 않는다.
    HopperCapacity,
    // 쓰지 않음(운반 드론). 값이 번호로 저장되므로 지우지 않는다.
    HaulerCount,
    // 쓰지 않음(운반 드론). 지우지 않는다.
    HaulerSpeed,
    // 쓰지 않음(운반 드론). 지우지 않는다.
    HaulerTakeRatio,
    // 쓰지 않음(목재 회수는 WarpShare가 0보다 크면 열린다). 값이 번호로 저장되므로 지우지 않는다.
    WarpUnlock,
    // 협동: 목재 회수 간격(초). 기본값은 CoopSettings.WarpCooldownSeconds. Fast Delivery.
    WarpCooldown,
    // 쓰지 않음(뿌리 회수는 순간이동과 겹쳐 뺐다). 값이 번호로 저장되므로 지우지 않는다.
    RecallInterval,
    // 쓰지 않음(뿌리 회수). 지우지 않는다.
    RecallRatio,
    // 협동: 파편 연쇄 파도 수(파편으로 쓰러진 나무가 다시 터지는 횟수). 씨앗 강화 Splinter Chain.
    SplinterChain,
    // 협동: 파편 반지름(m). 기본값은 PlayerStatsData.SplinterRadius. 쓸기 강화.
    SplinterRadius,
    // 협동: 번개 한 번에 맞는 나무 수. 기본값은 PlayerStatsData.LightningMaxTargets.
    LightningTargets,
    // 협동: 한 번 휘두를 때 파편으로 넘어가는 나무 한도. 기본값은 PlayerStatsData.SplinterMaxHits.
    SplinterMaxHits,
    // 안 쓴다(정화의 물결로 벤 나무만 분쇄기로 바로 간다, TreeFellerLedger). 에셋이 번호로 저장하므로 자리만 남긴다.
    WoodToGrinder,
    // 협동: 일꾼 수(기본 0). 일꾼 고용 강화가 1씩 올린다. CrewDirector가 이 수만큼 스폰한다.
    CrewCount,
    // 협동: 일꾼 작업 효율(휘두르기 빠르기에 곱함). 기본값은 CrewSettings.BaseEfficiency, 일꾼 도끼 강화가 %로 올린다.
    CrewEfficiency,
    // 협동: 손에 든 도끼 단계(기본 0 = 녹슨 도끼). 도끼 구매 카드가 1씩 올린다. AxeSkinSettings의 모델 번호.
    AxeTier,
    // 협동: 1 이상이면 정화의 물결(R)을 쓸 수 있다. 마지막 강화.
    CleansingWave,
    // 협동: 길을 여는 도끼(우클릭)가 내는 길의 길이(m, 기본 0 = 잠김). 씨앗 강화로 연다.
    GiantAxeLength,
    // 협동: 그 길의 폭(m). 기본값은 GiantAxeSettings.BaseWidth.
    GiantAxeWidth,
    // 협동: 나무를 벤 휘두르기에서 황금 통나무가 나올 확률(0~1). 씨앗 강화 Golden Log.
    GoldenLogChance,
    // 협동: 나무를 벤 휘두르기에서 큰 통나무가 굴러갈 확률(0~1). 골드 강화 Rolling Log.
    RollingLogChance,
    // 협동: 그 통나무가 구르는 거리(m). 기본값은 RollingLogSettings.BaseDistance.
    RollingLogDistance,
    // 협동: 목재 회수 한 번에 보내는 양(가방 목재에 대한 비율 0~1, 기본 0 = 잠김). 골드 강화 Direct Delivery.
    WarpShare,
}
