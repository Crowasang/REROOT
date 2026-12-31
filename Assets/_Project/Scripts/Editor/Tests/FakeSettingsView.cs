using R3;

// 테스트용 설정 창. 메인 화면·ESC 메뉴·설정 프레젠터 테스트가 같이 쓴다.
public sealed class FakeSettingsView : ISettingsView
{
    public readonly Subject<float> Music = new();
    public readonly Subject<float> Sfx = new();
    public readonly Subject<Language> Languages = new();
    public readonly Subject<Unit> Closes = new();
    public bool IsShown;
    public (float, float, float, Language) Drawn;
    public readonly Subject<int> Limits = new();
    public readonly Subject<GraphicsQuality> Qualities = new();
    public (int, GraphicsQuality, bool) DrawnGraphics;
    public readonly Subject<float> Master = new();
    public readonly Subject<float> Sensitivities = new();
    public readonly Subject<float> Fovs = new();
    public readonly Subject<bool> Inverts = new();
    public readonly Subject<bool> Shakes = new();
    public readonly Subject<bool> Fullscreens = new();
    public readonly Subject<Unit> Resets = new();
    public (float, bool, float, bool) DrawnControls;
    public readonly Subject<bool> ChopToggles = new();
    public readonly Subject<bool> Mutes = new();
    public readonly Subject<float> Brightnesses = new();
    public readonly Subject<Unit> Keys = new();
    public (bool, bool, float) DrawnOptions;

    public Observable<float> OnMusicVolumeChanged => Music;
    public Observable<float> OnSfxVolumeChanged => Sfx;
    public Observable<Language> OnLanguagePicked => Languages;
    public Observable<Unit> OnCloseClicked => Closes;
    public Observable<int> OnFrameLimitPicked => Limits;
    public Observable<GraphicsQuality> OnQualityPicked => Qualities;
    public Observable<float> OnMasterVolumeChanged => Master;
    public Observable<float> OnMouseSensitivityChanged => Sensitivities;
    public Observable<float> OnFieldOfViewChanged => Fovs;
    public Observable<bool> OnInvertLookPicked => Inverts;
    public Observable<bool> OnScreenShakePicked => Shakes;
    public Observable<bool> OnFullscreenPicked => Fullscreens;
    public Observable<Unit> OnResetClicked => Resets;
    public Observable<bool> OnChopTogglePicked => ChopToggles;
    public Observable<bool> OnBackgroundMutePicked => Mutes;
    public Observable<float> OnBrightnessChanged => Brightnesses;
    public Observable<Unit> OnKeysClicked => Keys;

    public void Show() => IsShown = true;

    public void Hide() => IsShown = false;

    public void SetSettings(float _masterVolume, float _musicVolume, float _sfxVolume, Language _language) => Drawn = (_masterVolume, _musicVolume, _sfxVolume, _language);

    public void SetGraphics(int _frameLimit, GraphicsQuality _quality, bool _isFullscreen) => DrawnGraphics = (_frameLimit, _quality, _isFullscreen);

    public void SetControls(float _mouseSensitivity, bool _isLookInverted, float _fieldOfView, bool _hasScreenShake)
        => DrawnControls = (_mouseSensitivity, _isLookInverted, _fieldOfView, _hasScreenShake);

    public void SetOptions(bool _isChopToggle, bool _isMutedInBackground, float _brightness) => DrawnOptions = (_isChopToggle, _isMutedInBackground, _brightness);
}
