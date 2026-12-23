using R3;

// 설정 창(메인 화면). 볼륨 슬라이더·언어·프레임 제한·그래픽 버튼·닫기를 알리고, 지금 설정을 그린다.
// 값은 ISettingsService·ILocalizationService에 있다(이 창은 보여 주기만 한다).
public interface ISettingsView
{
    // 슬라이더를 움직일 때마다(0~1)
    Observable<float> OnMusicVolumeChanged { get; }

    Observable<float> OnSfxVolumeChanged { get; }

    Observable<Language> OnLanguagePicked { get; }

    // 60, 120, 0(모니터 주사율까지)
    Observable<int> OnFrameLimitPicked { get; }

    Observable<GraphicsQuality> OnQualityPicked { get; }

    Observable<Unit> OnCloseClicked { get; }

    void Show();

    void Hide();

    // 지금 설정을 그린다(슬라이더 위치, 고른 언어 버튼).
    void SetSettings(float _musicVolume, float _sfxVolume, Language _language);

    // 고른 프레임 제한·그래픽 품질 버튼을 칠한다.
    void SetGraphics(int _frameLimit, GraphicsQuality _quality);
}
