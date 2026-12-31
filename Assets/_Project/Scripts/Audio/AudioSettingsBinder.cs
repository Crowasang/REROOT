using System;
using R3;
using UnityEngine;
using VContainer.Unity;

// 설정의 배경음·효과음 볼륨(전체 음량을 곱해)을 소리 출력에 넣는다. 처음 값도, 설정 창에서 바꾼 값도 바로 들어간다.
// 음소거를 골랐으면 다른 창으로 나가 있는 동안 0으로 한다.
public sealed class AudioSettingsBinder : IStartable, IDisposable
{
    private readonly ISettingsService _settings;
    private readonly IAudioService _audio;
    private readonly ReactiveProperty<bool> _isFocused = new(true);
    private readonly CompositeDisposable _disposables = new();

    public AudioSettingsBinder(ISettingsService _settings, IAudioService _audio)
    {
        this._settings = _settings;
        this._audio = _audio;
    }

    public void Start()
    {
        Observable<float> _master = _settings.MasterVolume.CombineLatest(_settings.IsMutedInBackground, _isFocused,
            (_volume, _isMuted, _focused) => _isMuted && !_focused ? 0f : _volume);
        _settings.MusicVolume.CombineLatest(_master, (_volume, _scale) => _volume * _scale)
            .Subscribe(_volume => _audio.SetMusicVolume(_volume)).AddTo(_disposables);
        _settings.SfxVolume.CombineLatest(_master, (_volume, _scale) => _volume * _scale)
            .Subscribe(_volume => _audio.SetSfxVolume(_volume)).AddTo(_disposables);
        Application.focusChanged += SetFocused;
    }

    /// <summary>게임 창이 앞에 있는지(Application.focusChanged가 부른다).</summary>
    public void SetFocused(bool _isFocused)
    {
        this._isFocused.Value = _isFocused;
    }

    public void Dispose()
    {
        Application.focusChanged -= SetFocused;
        _disposables.Dispose();
        _isFocused.Dispose();
    }
}
