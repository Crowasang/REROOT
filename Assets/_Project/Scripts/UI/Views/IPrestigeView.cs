using R3;

// 환생 스킬창. 환생한 직후 열려 세계수의 씨앗으로 영구 강화를 산다. 시스템을 모르고 표시와 클릭 알림만 한다.
public interface IPrestigeView
{
    Observable<UpgradeData> OnNodeClicked { get; }

    // 일반 강화 화면으로 돌아가기
    Observable<Unit> OnContinueClicked { get; }

    void Show();

    void Hide();

    void SetSeeds(int _seeds);

    // 지금까지 한 환생 횟수 / 최대 횟수
    void SetPrestigeCount(int _count, int _max);

    // nextCost: 다음 레벨 비용(씨앗). 최대 레벨이면 -1.
    void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, int _nextCost);

    void PlayPurchased(UpgradeData _upgrade);

    void PlayRejected(UpgradeData _upgrade);
}
