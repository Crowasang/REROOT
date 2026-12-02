using R3;

// UIManager 테스트용 가짜 HUD. 받은 호출을 기록한다.
internal sealed class FakeHudView : IHudView
{
    public readonly Subject<Unit> PauseClicks = new();
    public bool IsShown = true;
    public int Wood;

    public Observable<Unit> OnPauseClicked => PauseClicks;

    public void Show() => IsShown = true;

    public void Hide() => IsShown = false;

    public void SetTime(float _ratio, int _seconds)
    {
    }

    public void SetWood(int _wood) => Wood = _wood;
}
