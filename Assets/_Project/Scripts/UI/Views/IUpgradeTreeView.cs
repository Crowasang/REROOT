using R3;

// 강화 스킬트리 화면. 시스템을 모르고, 받은 값을 보여주고 클릭을 알리기만 한다.
public interface IUpgradeTreeView
{
    Observable<UpgradeData> OnNodeClicked { get; }

    // 숲으로 돌아가기
    Observable<Unit> OnStartClicked { get; }

    Observable<Unit> OnEndingConfirmed { get; }

    Observable<Unit> OnEndingCanceled { get; }

    // 스테이지 선택기의 ◀ ▶
    Observable<Unit> OnPreviousStageClicked { get; }

    Observable<Unit> OnNextStageClicked { get; }

    // 다음 세션에 들어갈 스테이지 이름과, 앞·뒤로 옮길 수 있는지(화살표 켜기)
    void SetStage(string _stageName, bool _hasPrevious, bool _hasNext);

    // 스테이지 이름을 누르면 스테이지 목록 창을 연다. 목록에서 고른 줄(인덱스), 바깥을 눌러 닫기.
    Observable<Unit> OnStageNameClicked { get; }

    Observable<int> OnStageListPicked { get; }

    Observable<Unit> OnStageListClosed { get; }

    void ShowStageList(System.Collections.Generic.IReadOnlyList<StageListItem> _items);

    void HideStageList();

    // REROOT(환생) 버튼과 확인 창
    Observable<Unit> OnPrestigeClicked { get; }

    Observable<Unit> OnPrestigeConfirmed { get; }

    Observable<Unit> OnPrestigeCanceled { get; }

    // 이번 회차에 번 목재 / 필요 목재, 지금 할 수 있는지, 최대 횟수를 다 했는지,
    // 아직 열어야 하는 스테이지 이름(이미 열었거나 조건이 없으면 null)
    void SetPrestige(int _runWood, int _requiredWood, bool _canPrestige, bool _isMaxed, string _requiredStage);

    void ShowPrestigeConfirm();

    void HidePrestigeConfirm();

    void Show();

    void Hide();

    void SetWood(int _wood);

    // nextCost: 다음 레벨 비용. 최대 레벨이면 -1.
    // requiredStage: NeedsPreviousStage일 때 먼저 열어야 하는 스테이지 이름(영어, 화면이 번역). 아니면 null.
    void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, int _nextCost, string _requiredStage);

    void PlayPurchased(UpgradeData _upgrade);

    void PlayRejected(UpgradeData _upgrade);

    void ShowEndingConfirm();

    void HideEndingConfirm();
}
