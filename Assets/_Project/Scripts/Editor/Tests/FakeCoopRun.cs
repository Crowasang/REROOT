using R3;

// 테스트용 판 흐름. 값을 직접 바꾸고, 요청 횟수를 센다.
public sealed class FakeCoopRun : ICoopRun
{
    public readonly ReactiveProperty<CoopRunState> StateValue = new(CoopRunState.Playing);
    public readonly ReactiveProperty<int> PrestigeValue = new(0);
    public readonly ReactiveProperty<int> TreesFelledValue = new(0);
    public readonly ReactiveProperty<long> CostValue = new(0);
    public readonly ReactiveProperty<int> SeedsPreviewValue = new(0);
    public readonly ReactiveProperty<int> LastSeedsValue = new(0);
    public readonly ReactiveProperty<bool> FinalForestValue = new(false);
    public bool IsHostValue = true;
    public int RerootRequests;
    public int StartRequests;

    public ReadOnlyReactiveProperty<CoopRunState> State => StateValue;
    public ReadOnlyReactiveProperty<int> PrestigeCount => PrestigeValue;
    public ReadOnlyReactiveProperty<int> TreesFelled => TreesFelledValue;
    public ReadOnlyReactiveProperty<long> RerootCost => CostValue;
    public ReadOnlyReactiveProperty<int> SeedsPreview => SeedsPreviewValue;
    public ReadOnlyReactiveProperty<int> LastSeedsGained => LastSeedsValue;
    public ReadOnlyReactiveProperty<bool> IsFinalForest => FinalForestValue;
    public readonly ReactiveProperty<double> EndingPlaySecondsValue = new(0d);
    public double CurrentPlaySecondsValue;
    public ReadOnlyReactiveProperty<double> EndingPlaySeconds => EndingPlaySecondsValue;
    public readonly ReactiveProperty<ulong> PlanterValue = new(0);
    public readonly ReactiveProperty<double> PlantStartValue = new(0d);
    public ReadOnlyReactiveProperty<ulong> PlanterClientId => PlanterValue;
    public ReadOnlyReactiveProperty<double> PlantStartTime => PlantStartValue;
    public double CurrentPlaySeconds => CurrentPlaySecondsValue;
    public bool IsHost => IsHostValue;

    public void RequestReroot() => RerootRequests++;

    public void RequestStartRun() => StartRequests++;
}
