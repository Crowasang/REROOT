using System;
using R3;
using UnityEngine;

// 플레이어 설정(Root): 배경음·효과음 볼륨, 프레임 제한, 그래픽 품질. 적용은 AudioSettingsBinder·FrameRateLimiter·GraphicsQualityApplier, 저장은 세이브 시스템이 한다.
public sealed class SettingsService : ISettingsService, ISaveable, IDisposable
{
    private readonly ReactiveProperty<float> _musicVolume = new(1f);
    private readonly ReactiveProperty<float> _sfxVolume = new(1f);
    private readonly ReactiveProperty<int> _frameLimit = new(FrameRatePolicy.DEFAULT_LIMIT);
    private readonly ReactiveProperty<GraphicsQuality> _quality = new(AutomaticQuality());
    // 직접 골랐을 때만 저장한다.
    private bool _isQualityPicked;

    public ReadOnlyReactiveProperty<float> MusicVolume => _musicVolume;
    public ReadOnlyReactiveProperty<float> SfxVolume => _sfxVolume;
    public ReadOnlyReactiveProperty<int> FrameLimit => _frameLimit;
    public ReadOnlyReactiveProperty<GraphicsQuality> Quality => _quality;

    public void SetMusicVolume(float _volume)
    {
        _musicVolume.Value = Mathf.Clamp01(_volume);
    }

    public void SetSfxVolume(float _volume)
    {
        _sfxVolume.Value = Mathf.Clamp01(_volume);
    }

    public void SetFrameLimit(int _limit)
    {
        _frameLimit.Value = Mathf.Max(FrameRatePolicy.MONITOR, _limit);
    }

    public void SetQuality(GraphicsQuality _quality)
    {
        _isQualityPicked = true;
        this._quality.Value = _quality;
    }

    public void Load(SaveData _data)
    {
        SetFrameLimit(_data.FrameLimit);
        _isQualityPicked = Enum.IsDefined(typeof(GraphicsQuality), _data.PickedQuality);
        _quality.Value = _isQualityPicked ? (GraphicsQuality)_data.PickedQuality : AutomaticQuality();
        SetMusicVolume(_data.MusicVolume);
        SetSfxVolume(_data.SfxVolume);
    }

    public void Write(SaveData _data)
    {
        _data.MusicVolume = _musicVolume.Value;
        _data.SfxVolume = _sfxVolume.Value;
        _data.FrameLimit = _frameLimit.Value;
        _data.PickedQuality = _isQualityPicked ? (int)_quality.Value : -1;
    }

    private static GraphicsQuality AutomaticQuality()
    {
        return GraphicsQualityPolicy.Default(SystemInfo.graphicsMemorySize, SystemInfo.graphicsDeviceVendorID, SystemInfo.graphicsDeviceName);
    }

    public void Dispose()
    {
        _musicVolume.Dispose();
        _sfxVolume.Dispose();
        _frameLimit.Dispose();
        _quality.Dispose();
    }
}
