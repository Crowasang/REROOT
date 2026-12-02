using R3;

// 일시정지 창 가짜
internal sealed class FakePauseView : IPauseView
{
    public readonly Subject<Unit> Resumes = new();
    public readonly Subject<Unit> Leaves = new();
    public readonly Subject<float> MusicChanges = new();
    public readonly Subject<float> SfxChanges = new();
    public readonly Subject<Language> LanguagePicks = new();
    public bool IsShown;
    public (float music, float sfx, Language language) Settings;

    public Observable<Unit> OnResume => Resumes;
    public Observable<Unit> OnLeave => Leaves;
    public Observable<float> OnMusicVolumeChanged => MusicChanges;
    public Observable<float> OnSfxVolumeChanged => SfxChanges;
    public Observable<Language> OnLanguagePicked => LanguagePicks;

    public void Show() => IsShown = true;

    public void Hide() => IsShown = false;

    public void SetSettings(float _music, float _sfx, Language _language) => Settings = (_music, _sfx, _language);
}
