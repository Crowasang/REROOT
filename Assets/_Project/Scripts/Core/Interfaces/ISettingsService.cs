using R3;

// 플레이어 설정(배경음·효과음 볼륨, 0~1). 언어는 ILocalizationService가 맡는다. 저장 대상이다.
public interface ISettingsService
{
    ReadOnlyReactiveProperty<float> MusicVolume { get; }

    ReadOnlyReactiveProperty<float> SfxVolume { get; }

    void SetMusicVolume(float _volume);

    void SetSfxVolume(float _volume);
}
