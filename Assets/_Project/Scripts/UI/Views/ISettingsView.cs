using R3;

// 설정 창(메인 화면). 볼륨 슬라이더·언어 버튼·닫기를 알리고, 지금 설정을 그린다.
// 값은 ISettingsService·ILocalizationService에 있다(이 창은 보여 주기만 한다).
public interface ISettingsView
{
    // 슬라이더를 움직일 때마다(0~1)
    Observable<float> OnMusicVolumeChanged { get; }

    Observable<float> OnSfxVolumeChanged { get; }

    Observable<Language> OnLanguagePicked { get; }

    Observable<Unit> OnCloseClicked { get; }

    void Show();

    void Hide();

    // 지금 설정을 그린다(슬라이더 위치, 고른 언어 버튼).
    void SetSettings(float _musicVolume, float _sfxVolume, Language _language);
}
