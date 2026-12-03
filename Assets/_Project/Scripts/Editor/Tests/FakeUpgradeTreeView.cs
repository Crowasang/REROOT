using System.Collections.Generic;
using R3;

// UpgradeState 테스트용 가짜 화면. 클릭을 흉내 내고, 받은 호출을 기록한다.
internal sealed class FakeUpgradeTreeView : IUpgradeTreeView
{
    public readonly Subject<UpgradeData> NodeClicks = new();
    public readonly Subject<Unit> StartClicks = new();
    public readonly Subject<Unit> Confirms = new();
    public readonly Subject<Unit> Cancels = new();
    public readonly Subject<Unit> PreviousStageClicks = new();
    public readonly Subject<Unit> NextStageClicks = new();
    public readonly Subject<Unit> PrestigeClicks = new();
    public readonly Subject<Unit> PrestigeConfirms = new();
    public readonly Subject<Unit> PrestigeCancels = new();
    public readonly Subject<Unit> StageNameClicks = new();
    public readonly Subject<int> StageListPicks = new();
    public readonly Subject<Unit> StageListCloses = new();
    public readonly List<StageListItem> StageList = new();
    public bool IsStageListShown;
    public readonly Dictionary<UpgradeData, UpgradeNodeState> States = new();
    public readonly Dictionary<UpgradeData, string> RequiredStages = new();
    public int PrestigeRunWood;
    public int PrestigeRequired;
    public bool CanPrestige;
    public bool IsPrestigeMaxed;
    public bool IsPrestigeConfirmShown;
    public string PrestigeRequiredStage;
    public string StageName;
    public bool HasPreviousStage;
    public bool HasNextStage;
    public readonly List<UpgradeData> Purchased = new();
    public readonly List<UpgradeData> Rejected = new();
    public bool IsShown;
    public bool IsConfirmShown;
    public int ConfirmShowCount;
    public int Wood;

    public Observable<UpgradeData> OnNodeClicked => NodeClicks;
    public Observable<Unit> OnStartClicked => StartClicks;
    public Observable<Unit> OnEndingConfirmed => Confirms;
    public Observable<Unit> OnEndingCanceled => Cancels;
    public Observable<Unit> OnPreviousStageClicked => PreviousStageClicks;
    public Observable<Unit> OnNextStageClicked => NextStageClicks;
    public Observable<Unit> OnPrestigeClicked => PrestigeClicks;
    public Observable<Unit> OnPrestigeConfirmed => PrestigeConfirms;
    public Observable<Unit> OnPrestigeCanceled => PrestigeCancels;
    public Observable<Unit> OnStageNameClicked => StageNameClicks;
    public Observable<int> OnStageListPicked => StageListPicks;
    public Observable<Unit> OnStageListClosed => StageListCloses;

    public void ShowStageList(IReadOnlyList<StageListItem> _items)
    {
        StageList.Clear();
        StageList.AddRange(_items);
        IsStageListShown = true;
    }

    public void HideStageList() => IsStageListShown = false;

    public void SetPrestige(int _runWood, int _requiredWood, bool _canPrestige, bool _isMaxed, string _requiredStage)
    {
        PrestigeRequiredStage = _requiredStage;
        PrestigeRunWood = _runWood;
        PrestigeRequired = _requiredWood;
        CanPrestige = _canPrestige;
        IsPrestigeMaxed = _isMaxed;
    }

    public void ShowPrestigeConfirm() => IsPrestigeConfirmShown = true;

    public void HidePrestigeConfirm() => IsPrestigeConfirmShown = false;

    public void SetStage(string _stageName, bool _hasPrevious, bool _hasNext)
    {
        StageName = _stageName;
        HasPreviousStage = _hasPrevious;
        HasNextStage = _hasNext;
    }

    public void Show() => IsShown = true;

    public void Hide() => IsShown = false;

    public void SetWood(int _wood) => Wood = _wood;

    public void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, int _nextCost, string _requiredStage)
    {
        States[_upgrade] = _state;
        RequiredStages[_upgrade] = _requiredStage;
    }

    public void PlayPurchased(UpgradeData _upgrade) => Purchased.Add(_upgrade);

    public void PlayRejected(UpgradeData _upgrade) => Rejected.Add(_upgrade);

    public void ShowEndingConfirm()
    {
        IsConfirmShown = true;
        ConfirmShowCount++;
    }

    public void HideEndingConfirm() => IsConfirmShown = false;
}
