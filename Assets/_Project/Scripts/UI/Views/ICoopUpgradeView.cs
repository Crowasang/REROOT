using R3;

// 협동 강화창(Tab). 시스템을 모르고, 받은 값을 보여주고 입력을 알리기만 한다.
public interface ICoopUpgradeView
{
    // Tab: 열려 있으면 닫고, 닫혀 있으면 연다(무엇을 할지는 프레젠터가 정한다).
    Observable<Unit> OnToggleRequested { get; }

    // 닫기 버튼(게임으로 돌아가며 커서를 다시 잠근다)
    Observable<Unit> OnCloseRequested { get; }

    // ESC(닫고 커서는 풀린 채로 둔다)
    Observable<Unit> OnCancelRequested { get; }

    Observable<UpgradeData> OnNodeClicked { get; }

    void Show();

    void Hide();

    // 켜면 모든 탭의 카드를 한꺼번에 깨운다(로딩 화면 뒤에서 미리 그릴 때만). 끄면 고른 탭만 남는다.
    void SetAllTabsShown(bool _isShown);

    void SetMoney(long _money);

    // 팀 씨앗(돈 옆에 같이 보인다. 씨앗 탭 강화를 산다)
    void SetSeeds(int _seeds);

    // 숲 전체 중 벤 나무(위쪽 % 표시)
    void SetForestProgress(long _felled, long _total);

    // nextCost: 다음 레벨 비용. 최대 레벨이면 -1. canAfford: 그 강화의 재화(돈·씨앗)로 다음 레벨을 살 수 있는지.
    void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, long _nextCost, bool _canAfford);

    void PlayPurchased(UpgradeData _upgrade);

    void PlayRejected(UpgradeData _upgrade);
}
