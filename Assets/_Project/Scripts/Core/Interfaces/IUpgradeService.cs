using R3;

// 강화 단계를 들고 있고, 구매를 처리한다. 저장 대상이다.
public interface IUpgradeService
{
    // 어떤 강화의 단계가 올랐을 때(구매, 불러오기)
    Observable<UpgradeData> OnLevelChanged { get; }

    int GetLevel(UpgradeData _upgrade);

    bool IsMaxLevel(UpgradeData _upgrade);

    // 선행 강화를 모두 1레벨 이상 샀으면 true. 선행이 없으면 처음부터 true.
    bool IsUnlocked(UpgradeData _upgrade);

    // 다음 단계 비용. 최대 단계면 -1.
    long GetNextCost(UpgradeData _upgrade);

    bool CanPurchase(UpgradeData _upgrade);

    // 재화가 모자라거나 최대 단계면 false를 돌려주고 아무것도 바꾸지 않는다.
    bool TryPurchase(UpgradeData _upgrade);

    // 판 초기화: 목재로 사는 강화(일반 강화·스테이지 해금)만 0으로 되돌린다. 씨앗으로 산 영구 강화는 남는다.
    void ResetRunUpgrades();
}
