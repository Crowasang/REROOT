using R3;

// 남은 시간을 바깥에서 넣는 가짜 타이머
internal sealed class FakeSessionTimer : ISessionTimer
{
    public readonly ReactiveProperty<float> RemainingTime = new(0f);
    public readonly Subject<Unit> TimeUp = new();

    public float Duration { get; private set; }
    public ReadOnlyReactiveProperty<float> Remaining => RemainingTime;
    public Observable<Unit> OnTimeUp => TimeUp;

    public void Begin(float _duration)
    {
        Duration = _duration;
        RemainingTime.Value = _duration;
    }

    public void Stop()
    {
    }
}
