using R3;

// 일시정지 창 가짜
internal sealed class FakePauseView : IPauseView
{
    public readonly Subject<Unit> Resumes = new();
    public readonly Subject<Unit> Leaves = new();
    public bool IsShown;

    public Observable<Unit> OnResume => Resumes;
    public Observable<Unit> OnLeave => Leaves;

    public void Show() => IsShown = true;

    public void Hide() => IsShown = false;
}
