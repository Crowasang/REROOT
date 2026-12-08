using System;
using R3;
using VContainer.Unity;

// 설정의 배경음·효과음 볼륨을 소리 출력에 넣는다. 처음 값도, 설정 창에서 바꾼 값도 바로 들어간다.
public sealed class AudioSettingsBinder : IStartable, IDisposable
{
    private readonly ISettingsService _settings;
    private readonly IAudioService _audio;
    private readonly CompositeDisposable _disposables = new();

    public AudioSettingsBinder(ISettingsService _settings, IAudioService _audio)
    {
        this._settings = _settings;
        this._audio = _audio;
    }

    public void Start()
    {
        _settings.MusicVolume.Subscribe(_volume => _audio.SetMusicVolume(_volume)).AddTo(_disposables);
        _settings.SfxVolume.Subscribe(_volume => _audio.SetSfxVolume(_volume)).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }
}
