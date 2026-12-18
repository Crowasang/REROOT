using R3;

// 테스트용 판 흐름. 값을 직접 바꾼다.
public sealed class FakeCoopRun : ICoopRun
{
    public readonly ReactiveProperty<CoopRunState> StateValue = new(CoopRunState.Playing);
    public readonly ReactiveProperty<int> TreesFelledValue = new(0);
    public bool IsHostValue = true;

    public ReadOnlyReactiveProperty<CoopRunState> State => StateValue;
    public ReadOnlyReactiveProperty<int> TreesFelled => TreesFelledValue;
    public readonly ReactiveProperty<double> EndingPlaySecondsValue = new(0d);
    public double CurrentPlaySecondsValue;
    public ReadOnlyReactiveProperty<double> EndingPlaySeconds => EndingPlaySecondsValue;
    public readonly ReactiveProperty<ulong> PlanterValue = new(0);
    public readonly ReactiveProperty<double> PlantStartValue = new(0d);
    public ReadOnlyReactiveProperty<ulong> PlanterClientId => PlanterValue;
    public ReadOnlyReactiveProperty<double> PlantStartTime => PlantStartValue;
    public double CurrentPlaySeconds => CurrentPlaySecondsValue;
    public bool IsHost => IsHostValue;
}
