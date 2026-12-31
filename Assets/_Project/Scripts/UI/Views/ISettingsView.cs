using R3;

// 설정 창(메인 화면·협동 ESC 메뉴). 소리·조작·화면·언어를 바꾼 것과 기본값으로·닫기를 알리고, 지금 설정을 그린다.
// 값은 ISettingsService·ILocalizationService에 있다(이 창은 보여 주기만 한다).
public interface ISettingsView
{
    // 슬라이더를 움직일 때마다(0~1)
    Observable<float> OnMasterVolumeChanged { get; }

    Observable<float> OnMusicVolumeChanged { get; }

    Observable<float> OnSfxVolumeChanged { get; }

    Observable<Language> OnLanguagePicked { get; }

    // 60, 120, 0(모니터 주사율까지)
    Observable<int> OnFrameLimitPicked { get; }

    Observable<GraphicsQuality> OnQualityPicked { get; }

    // true면 전체 화면, false면 창 모드
    Observable<bool> OnFullscreenPicked { get; }

    // 기본 감도의 배수
    Observable<float> OnMouseSensitivityChanged { get; }

    Observable<bool> OnInvertLookPicked { get; }

    // 도
    Observable<float> OnFieldOfViewChanged { get; }

    Observable<bool> OnScreenShakePicked { get; }

    // true면 한 번 눌러 계속 베기, false면 누르고 있기
    Observable<bool> OnChopTogglePicked { get; }

    Observable<bool> OnBackgroundMutePicked { get; }

    // 1이 원래 밝기
    Observable<float> OnBrightnessChanged { get; }

    // 키 설정 화면 열기(KeyBindingPresenter)
    Observable<Unit> OnKeysClicked { get; }

    Observable<Unit> OnResetClicked { get; }

    Observable<Unit> OnCloseClicked { get; }

    void Show();

    void Hide();

    // 지금 설정을 그린다(슬라이더 위치, 고른 언어 버튼).
    void SetSettings(float _masterVolume, float _musicVolume, float _sfxVolume, Language _language);

    // 고른 프레임 제한·그래픽 품질·화면 모드 버튼을 칠한다.
    void SetGraphics(int _frameLimit, GraphicsQuality _quality, bool _isFullscreen);

    // 감도·시야각 슬라이더와 켬/끔 버튼을 그린다.
    void SetControls(float _mouseSensitivity, bool _isLookInverted, float _fieldOfView, bool _hasScreenShake);

    // 베기 방식·음소거 버튼과 밝기 슬라이더를 그린다.
    void SetOptions(bool _isChopToggle, bool _isMutedInBackground, float _brightness);
}
