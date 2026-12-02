using R3;

// 일시정지(설정) 창. 숲을 나가 강화하러 갈지, 계속 벨지 묻고, 볼륨과 언어를 바꾼다.
public interface IPauseView
{
    Observable<Unit> OnResume { get; }

    Observable<Unit> OnLeave { get; }

    // 슬라이더를 움직일 때마다(0~1)
    Observable<float> OnMusicVolumeChanged { get; }

    Observable<float> OnSfxVolumeChanged { get; }

    Observable<Language> OnLanguagePicked { get; }

    void Show();

    void Hide();

    // 지금 설정을 그린다(슬라이더 위치, 고른 언어 버튼).
    void SetSettings(float _musicVolume, float _sfxVolume, Language _language);
}
