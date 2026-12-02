using R3;

// 일시정지 상태만 들고 있는 가짜
internal sealed class FakePauseService : IPauseService
{
    public readonly ReactiveProperty<bool> Paused = new(false);

    public ReadOnlyReactiveProperty<bool> IsPaused => Paused;

    public void Pause() => Paused.Value = true;

    public void Resume() => Paused.Value = false;
}
