using R3;

// 플레이어 설정(볼륨 0~1, 프레임 제한, 그래픽 품질, 화면 모드, 마우스 감도·상하 반전, 시야각, 밝기, 화면 흔들림, 베기 방식, 창이 뒤에 있을 때 음소거). 언어는 ILocalizationService가 맡는다. 저장 대상이다.
public interface ISettingsService
{
    /// <summary>배경음·효과음 둘 다에 곱하는 전체 음량.</summary>
    ReadOnlyReactiveProperty<float> MasterVolume { get; }

    ReadOnlyReactiveProperty<float> MusicVolume { get; }

    ReadOnlyReactiveProperty<float> SfxVolume { get; }

    /// <summary>초당 프레임 제한. 0(FrameRatePolicy.MONITOR)이면 모니터 주사율까지.</summary>
    ReadOnlyReactiveProperty<int> FrameLimit { get; }

    ReadOnlyReactiveProperty<GraphicsQuality> Quality { get; }

    /// <summary>전체 화면이면 true, 창 모드면 false. 유니티가 기억하므로 세이브에는 없다.</summary>
    ReadOnlyReactiveProperty<bool> IsFullscreen { get; }

    /// <summary>기본 감도에 곱하는 배수(ViewSettingsPolicy).</summary>
    ReadOnlyReactiveProperty<float> MouseSensitivity { get; }

    ReadOnlyReactiveProperty<bool> IsLookInverted { get; }

    /// <summary>1인칭 카메라의 위아래 시야각(도).</summary>
    ReadOnlyReactiveProperty<float> FieldOfView { get; }

    ReadOnlyReactiveProperty<bool> HasScreenShake { get; }

    /// <summary>켜면 베기 키를 한 번 눌러 계속 베고 다시 눌러 멈춘다. 끄면 누르고 있는 동안만 벤다.</summary>
    ReadOnlyReactiveProperty<bool> IsChopToggle { get; }

    /// <summary>켜면 다른 창으로 나가 있는 동안 소리를 끈다.</summary>
    ReadOnlyReactiveProperty<bool> IsMutedInBackground { get; }

    /// <summary>3D 화면 밝기 배수(1이 원래 밝기).</summary>
    ReadOnlyReactiveProperty<float> Brightness { get; }

    void SetMasterVolume(float _volume);

    void SetMusicVolume(float _volume);

    void SetSfxVolume(float _volume);

    void SetFrameLimit(int _limit);

    void SetQuality(GraphicsQuality _quality);

    void SetFullscreen(bool _isFullscreen);

    void SetMouseSensitivity(float _sensitivity);

    void SetLookInverted(bool _isInverted);

    void SetFieldOfView(float _degrees);

    void SetScreenShake(bool _isOn);

    void SetChopToggle(bool _isOn);

    void SetMutedInBackground(bool _isOn);

    void SetBrightness(float _brightness);

    /// <summary>언어와 키(IKeyBindings)만 빼고 모두 처음 값으로 돌린다.</summary>
    void ResetToDefaults();
}
