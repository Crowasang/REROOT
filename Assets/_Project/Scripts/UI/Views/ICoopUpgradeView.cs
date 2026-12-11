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

    void SetMoney(long _money);

    // 팀 씨앗(돈 옆에 같이 보인다. 씨앗 탭 강화를 산다)
    void SetSeeds(int _seeds);

    // 숲 전체 중 벤 나무(위쪽 % 표시)
    void SetForestProgress(long _felled, long _total);

    // nextCost: 다음 레벨 비용. 최대 레벨이면 -1. canAfford: 그 강화의 재화(돈·씨앗)로 다음 레벨을 살 수 있는지.
    void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, long _nextCost, bool _canAfford);

    void PlayPurchased(UpgradeData _upgrade);

    void PlayRejected(UpgradeData _upgrade);

    // REROOT 카드의 확인 창에서 Reroot를 눌렀을 때(확인 창은 뷰가 연다)
    Observable<Unit> OnRerootConfirmed { get; }

    /// <summary>
    /// REROOT 카드: 비용·받을 씨앗은 모두에게 보이고, 버튼은 호스트 화면에만 있다(참가자는 안내 글자).
    /// 마지막 숲(환생 스킬을 다 삼)이면 버튼·비용 대신 "100만 그루를 모두 베세요" 안내만 보인다.
    /// </summary>
    void SetReroot(long _cost, int _seeds, bool _canAfford, bool _isHost, bool _isFinalForest);
}
