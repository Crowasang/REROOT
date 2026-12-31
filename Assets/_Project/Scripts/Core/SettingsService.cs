using System;
using R3;
using UnityEngine;

// 플레이어 설정(Root). 적용은 AudioSettingsBinder·FrameRateLimiter·GraphicsQualityApplier·DisplayModeApplier·FirstPersonLook·FieldOfViewPresenter·BrightnessPresenter 등 쓰는 쪽이,
// 저장은 세이브 시스템이 한다.
public sealed class SettingsService : ISettingsService, ISaveable, IDisposable
{
    private readonly ReactiveProperty<float> _masterVolume = new(1f);
    private readonly ReactiveProperty<float> _musicVolume = new(1f);
    private readonly ReactiveProperty<float> _sfxVolume = new(1f);
    private readonly ReactiveProperty<int> _frameLimit = new(FrameRatePolicy.DEFAULT_LIMIT);
    private readonly ReactiveProperty<GraphicsQuality> _quality = new(AutomaticQuality());
    private readonly ReactiveProperty<bool> _isFullscreen = new(Screen.fullScreen);
    private readonly ReactiveProperty<float> _mouseSensitivity = new(ViewSettingsPolicy.DEFAULT_SENSITIVITY);
    private readonly ReactiveProperty<bool> _isLookInverted = new(false);
    private readonly ReactiveProperty<float> _fieldOfView = new(ViewSettingsPolicy.DEFAULT_FOV);
    private readonly ReactiveProperty<bool> _hasScreenShake = new(true);
    private readonly ReactiveProperty<bool> _isChopToggle = new(false);
    private readonly ReactiveProperty<bool> _isMutedInBackground = new(false);
    private readonly ReactiveProperty<float> _brightness = new(ViewSettingsPolicy.DEFAULT_BRIGHTNESS);
    // 직접 골랐을 때만 저장한다.
    private bool _isQualityPicked;

    public ReadOnlyReactiveProperty<float> MasterVolume => _masterVolume;
    public ReadOnlyReactiveProperty<float> MusicVolume => _musicVolume;
    public ReadOnlyReactiveProperty<float> SfxVolume => _sfxVolume;
    public ReadOnlyReactiveProperty<int> FrameLimit => _frameLimit;
    public ReadOnlyReactiveProperty<GraphicsQuality> Quality => _quality;
    public ReadOnlyReactiveProperty<bool> IsFullscreen => _isFullscreen;
    public ReadOnlyReactiveProperty<float> MouseSensitivity => _mouseSensitivity;
    public ReadOnlyReactiveProperty<bool> IsLookInverted => _isLookInverted;
    public ReadOnlyReactiveProperty<float> FieldOfView => _fieldOfView;
    public ReadOnlyReactiveProperty<bool> HasScreenShake => _hasScreenShake;
    public ReadOnlyReactiveProperty<bool> IsChopToggle => _isChopToggle;
    public ReadOnlyReactiveProperty<bool> IsMutedInBackground => _isMutedInBackground;
    public ReadOnlyReactiveProperty<float> Brightness => _brightness;

    public void SetMasterVolume(float _volume)
    {
        _masterVolume.Value = Mathf.Clamp01(_volume);
    }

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

    public void SetFullscreen(bool _isFullscreen)
    {
        this._isFullscreen.Value = _isFullscreen;
    }

    public void SetMouseSensitivity(float _sensitivity)
    {
        _mouseSensitivity.Value = ViewSettingsPolicy.Sensitivity(_sensitivity);
    }

    public void SetLookInverted(bool _isInverted)
    {
        _isLookInverted.Value = _isInverted;
    }

    public void SetFieldOfView(float _degrees)
    {
        _fieldOfView.Value = ViewSettingsPolicy.FieldOfView(_degrees);
    }

    public void SetScreenShake(bool _isOn)
    {
        _hasScreenShake.Value = _isOn;
    }

    public void SetChopToggle(bool _isOn)
    {
        _isChopToggle.Value = _isOn;
    }

    public void SetMutedInBackground(bool _isOn)
    {
        _isMutedInBackground.Value = _isOn;
    }

    public void SetBrightness(float _brightness)
    {
        this._brightness.Value = ViewSettingsPolicy.Brightness(_brightness);
    }

    public void ResetToDefaults()
    {
        // 세이브에 아무것도 없을 때와 같은 값
        Load(new SaveData());
        SetFullscreen(true);
    }

    public void Load(SaveData _data)
    {
        SetMasterVolume(_data.MasterVolume);
        SetMouseSensitivity(_data.MouseSensitivity);
        SetLookInverted(_data.IsLookInverted);
        SetFieldOfView(_data.FieldOfView);
        SetScreenShake(_data.HasScreenShake);
        SetChopToggle(_data.IsChopToggle);
        SetMutedInBackground(_data.IsMutedInBackground);
        SetBrightness(_data.Brightness);
        SetFrameLimit(_data.FrameLimit);
        _isQualityPicked = Enum.IsDefined(typeof(GraphicsQuality), _data.PickedQuality);
        _quality.Value = _isQualityPicked ? (GraphicsQuality)_data.PickedQuality : AutomaticQuality();
        SetMusicVolume(_data.MusicVolume);
        SetSfxVolume(_data.SfxVolume);
    }

    public void Write(SaveData _data)
    {
        _data.MasterVolume = _masterVolume.Value;
        _data.MouseSensitivity = _mouseSensitivity.Value;
        _data.IsLookInverted = _isLookInverted.Value;
        _data.FieldOfView = _fieldOfView.Value;
        _data.HasScreenShake = _hasScreenShake.Value;
        _data.IsChopToggle = _isChopToggle.Value;
        _data.IsMutedInBackground = _isMutedInBackground.Value;
        _data.Brightness = _brightness.Value;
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
        _masterVolume.Dispose();
        _isFullscreen.Dispose();
        _mouseSensitivity.Dispose();
        _isLookInverted.Dispose();
        _fieldOfView.Dispose();
        _hasScreenShake.Dispose();
        _isChopToggle.Dispose();
        _isMutedInBackground.Dispose();
        _brightness.Dispose();
        _musicVolume.Dispose();
        _sfxVolume.Dispose();
        _frameLimit.Dispose();
        _quality.Dispose();
    }
}
