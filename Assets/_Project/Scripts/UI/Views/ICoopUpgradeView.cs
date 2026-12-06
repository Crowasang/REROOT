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

    void SetMoney(int _money);

    // nextCost: 다음 레벨 비용. 최대 레벨이면 -1.
    void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, int _nextCost);

    void PlayPurchased(UpgradeData _upgrade);

    void PlayRejected(UpgradeData _upgrade);
}
