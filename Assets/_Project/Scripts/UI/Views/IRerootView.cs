using R3;

// REROOT 화면(씨앗 강화창). 판이 끝난 뒤 모두에게 보이고, 씨앗 강화는 누구나 사고, 다음 판 시작은 호스트만 누른다.
// 시스템을 모르고, 받은 값을 보여주고 입력을 알리기만 한다.
public interface IRerootView
{
    Observable<UpgradeData> OnNodeClicked { get; }

    // 호스트의 Start 버튼
    Observable<Unit> OnStartClicked { get; }

    void Show();

    void Hide();

    /// <summary>이번 REROOT로 받은 씨앗</summary>
    void SetSeedsGained(int _seeds);

    /// <summary>지금 가진 팀 씨앗(노드의 "살 수 있음" 표시에도 쓴다). SetNode보다 먼저 부른다.</summary>
    void SetSeeds(int _seeds);

    void SetPrestigeCount(int _count);

    /// <summary>호스트: Start 버튼 / 참가자: "Waiting for host..." 글자</summary>
    void SetHostControls(bool _isHost);

    // nextCost: 다음 레벨 비용. 최대 레벨이면 -1.
    void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, long _nextCost);

    void PlayPurchased(UpgradeData _upgrade);

    void PlayRejected(UpgradeData _upgrade);
}
