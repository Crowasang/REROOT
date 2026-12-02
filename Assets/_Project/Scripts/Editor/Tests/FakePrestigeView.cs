using System.Collections.Generic;
using R3;

// 환생 스킬창 가짜. 클릭을 흉내 내고 받은 호출을 기록한다.
internal sealed class FakePrestigeView : IPrestigeView
{
    public readonly Subject<UpgradeData> NodeClicks = new();
    public readonly Subject<Unit> ContinueClicks = new();
    public readonly Dictionary<UpgradeData, UpgradeNodeState> States = new();
    public readonly List<UpgradeData> Purchased = new();
    public readonly List<UpgradeData> Rejected = new();
    public bool IsShown;
    public int Seeds;
    public int PrestigeCount;

    public Observable<UpgradeData> OnNodeClicked => NodeClicks;
    public Observable<Unit> OnContinueClicked => ContinueClicks;

    public void Show() => IsShown = true;

    public void Hide() => IsShown = false;

    public void SetSeeds(int _seeds) => Seeds = _seeds;

    public void SetPrestigeCount(int _count, int _max) => PrestigeCount = _count;

    public void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, int _nextCost) => States[_upgrade] = _state;

    public void PlayPurchased(UpgradeData _upgrade) => Purchased.Add(_upgrade);

    public void PlayRejected(UpgradeData _upgrade) => Rejected.Add(_upgrade);
}
