using R3;

// 테스트용 설정 창. 메인 화면·ESC 메뉴·설정 프레젠터 테스트가 같이 쓴다.
public sealed class FakeSettingsView : ISettingsView
{
    public readonly Subject<float> Music = new();
    public readonly Subject<float> Sfx = new();
    public readonly Subject<Language> Languages = new();
    public readonly Subject<Unit> Closes = new();
    public bool IsShown;
    public (float, float, Language) Drawn;
    public readonly Subject<int> Limits = new();
    public readonly Subject<GraphicsQuality> Qualities = new();
    public (int, GraphicsQuality) DrawnGraphics;

    public Observable<float> OnMusicVolumeChanged => Music;
    public Observable<float> OnSfxVolumeChanged => Sfx;
    public Observable<Language> OnLanguagePicked => Languages;
    public Observable<Unit> OnCloseClicked => Closes;
    public Observable<int> OnFrameLimitPicked => Limits;
    public Observable<GraphicsQuality> OnQualityPicked => Qualities;

    public void Show() => IsShown = true;

    public void Hide() => IsShown = false;

    public void SetSettings(float _musicVolume, float _sfxVolume, Language _language) => Drawn = (_musicVolume, _sfxVolume, _language);

    public void SetGraphics(int _frameLimit, GraphicsQuality _quality) => DrawnGraphics = (_frameLimit, _quality);
}
