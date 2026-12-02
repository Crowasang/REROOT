using System;
using R3;
using UnityEngine;

// 플레이어 설정(Root): 배경음·효과음 볼륨. 소리에 적용하는 건 AudioManager, 저장은 세이브 시스템이 한다.
public sealed class SettingsService : ISettingsService, ISaveable, IDisposable
{
    private readonly ReactiveProperty<float> _musicVolume = new(1f);
    private readonly ReactiveProperty<float> _sfxVolume = new(1f);

    public ReadOnlyReactiveProperty<float> MusicVolume => _musicVolume;
    public ReadOnlyReactiveProperty<float> SfxVolume => _sfxVolume;

    public void SetMusicVolume(float _volume)
    {
        _musicVolume.Value = Mathf.Clamp01(_volume);
    }

    public void SetSfxVolume(float _volume)
    {
        _sfxVolume.Value = Mathf.Clamp01(_volume);
    }

    public void Load(SaveData _data)
    {
        SetMusicVolume(_data.MusicVolume);
        SetSfxVolume(_data.SfxVolume);
    }

    public void Write(SaveData _data)
    {
        _data.MusicVolume = _musicVolume.Value;
        _data.SfxVolume = _sfxVolume.Value;
    }

    public void Dispose()
    {
        _musicVolume.Dispose();
        _sfxVolume.Dispose();
    }
}
