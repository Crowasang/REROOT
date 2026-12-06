using R3;

// 협동 팀 강화. 누가 사든 팀 지갑에서 빠지고 모두에게 적용된다.
// 레벨은 각 컴퓨터의 IUpgradeService(협동 씬 것)에서 읽는다. 호스트가 정한 레벨이 참가자에게 맞춰진다.
public interface ITeamUpgrades
{
    /// <summary>강화를 사 달라고 호스트에 요청한다. 결과는 OnPurchaseResult로 온다.</summary>
    void RequestPurchase(UpgradeData _upgrade);

    /// <summary>내가 보낸 구매 요청의 결과</summary>
    Observable<UpgradePurchaseResult> OnPurchaseResult { get; }
}
