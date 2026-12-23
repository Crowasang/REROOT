using R3;

// 플레이어 설정(배경음·효과음 볼륨 0~1, 프레임 제한, 그래픽 품질). 언어는 ILocalizationService가 맡는다. 저장 대상이다.
public interface ISettingsService
{
    ReadOnlyReactiveProperty<float> MusicVolume { get; }

    ReadOnlyReactiveProperty<float> SfxVolume { get; }

    /// <summary>초당 프레임 제한. 0(FrameRatePolicy.MONITOR)이면 모니터 주사율까지.</summary>
    ReadOnlyReactiveProperty<int> FrameLimit { get; }

    ReadOnlyReactiveProperty<GraphicsQuality> Quality { get; }

    void SetMusicVolume(float _volume);

    void SetSfxVolume(float _volume);

    void SetFrameLimit(int _limit);

    void SetQuality(GraphicsQuality _quality);
}
