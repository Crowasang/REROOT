using R3;

// 강화 스킬트리 화면. 시스템을 모르고, 받은 값을 보여주고 클릭을 알리기만 한다.
public interface IUpgradeTreeView
{
    Observable<UpgradeData> OnNodeClicked { get; }

    // 숲으로 돌아가기
    Observable<Unit> OnStartClicked { get; }

    Observable<Unit> OnEndingConfirmed { get; }

    Observable<Unit> OnEndingCanceled { get; }

    void Show();

    void Hide();

    void SetWood(int _wood);

    // nextCost: 다음 레벨 비용. 최대 레벨이면 -1.
    void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, int _nextCost);

    void PlayPurchased(UpgradeData _upgrade);

    void PlayRejected(UpgradeData _upgrade);

    void ShowEndingConfirm();

    void HideEndingConfirm();
}
