using System.Collections.Generic;
using R3;

// 테스트용 REROOT 화면. 받은 값과 호출 횟수를 기록한다.
public sealed class FakeRerootView : IRerootView
{
    public readonly Subject<UpgradeData> Click = new();
    public readonly Subject<Unit> StartClick = new();
    public readonly Dictionary<UpgradeData, (UpgradeNodeState state, int level, long cost)> Nodes = new();
    public readonly List<string> Effects = new();
    public bool IsVisible;
    public int ShowCount;
    public int HideCount;
    public int SeedsGained = -1;
    public int Seeds = -1;
    public int Prestige = -1;
    public bool? IsHost;

    public Observable<UpgradeData> OnNodeClicked => Click;
    public Observable<Unit> OnStartClicked => StartClick;

    public void Show()
    {
        IsVisible = true;
        ShowCount++;
    }

    public void Hide()
    {
        IsVisible = false;
        HideCount++;
    }

    public void SetSeedsGained(int _seeds) => SeedsGained = _seeds;

    public void SetSeeds(int _seeds) => Seeds = _seeds;

    public void SetPrestigeCount(int _count) => Prestige = _count;

    public void SetHostControls(bool _isHost) => IsHost = _isHost;

    public void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, long _nextCost) => Nodes[_upgrade] = (_state, _level, _nextCost);

    public void PlayPurchased(UpgradeData _upgrade) => Effects.Add("bought " + _upgrade.Id);

    public void PlayRejected(UpgradeData _upgrade) => Effects.Add("rejected " + _upgrade.Id);
}
