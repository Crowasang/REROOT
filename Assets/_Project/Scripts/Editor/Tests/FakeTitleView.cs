using R3;

// 메인 화면 메뉴의 가짜. 버튼을 직접 누르고, 받은 저장 요약을 본다.
public sealed class FakeTitleView : ITitleView
{
    public readonly Subject<Unit> ContinueClicks = new();
    public readonly Subject<Unit> NewGameClicks = new();
    public readonly Subject<Unit> JoinClicks = new();
    public readonly Subject<Unit> SettingsClicks = new();
    public readonly Subject<Unit> CreditsClicks = new();
    public readonly Subject<Unit> QuitClicks = new();
    public TitleSaveSummary Save;
    public int SaveCount;

    public Observable<Unit> OnContinueClicked => ContinueClicks;
    public Observable<Unit> OnNewGameClicked => NewGameClicks;
    public Observable<Unit> OnJoinClicked => JoinClicks;
    public Observable<Unit> OnSettingsClicked => SettingsClicks;
    public Observable<Unit> OnCreditsClicked => CreditsClicks;
    public Observable<Unit> OnQuitClicked => QuitClicks;

    public void SetSave(TitleSaveSummary _save)
    {
        Save = _save;
        SaveCount++;
    }
}
