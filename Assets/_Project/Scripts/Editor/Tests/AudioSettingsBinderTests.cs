using NUnit.Framework;
using UnityEngine;

// 설정의 배경음·효과음 볼륨이 바뀌면 소리 출력에 바로 들어간다.
public class AudioSettingsBinderTests
{
    private sealed class FakeAudio : IAudioService
    {
        public float Sfx = -1f;
        public float Music = -1f;

        public void PlaySfx(SoundId _id) { }

        public void PlaySfxAt(SoundId _id, Vector3 _position) { }

        public void PlayMusic(MusicId _id) { }

        public void StopMusic() { }

        public void SetMusicDucked(bool _isDucked) { }

        public void SetSfxVolume(float _volume) => Sfx = _volume;

        public void SetMusicVolume(float _volume) => Music = _volume;
    }

    [Test]
    public void Start_AppliesCurrentVolumes_AndFollowsChanges()
    {
        SettingsService _settings = new();
        _settings.SetMusicVolume(0.4f);
        FakeAudio _audio = new();
        AudioSettingsBinder _binder = new(_settings, _audio);

        _binder.Start();
        Assert.AreEqual(0.4f, _audio.Music, 0.001f);
        Assert.AreEqual(1f, _audio.Sfx, 0.001f);

        _settings.SetSfxVolume(0.2f);
        Assert.AreEqual(0.2f, _audio.Sfx, 0.001f);

        // 전체 음량은 둘 다에 곱해진다
        _settings.SetMasterVolume(0.5f);
        Assert.AreEqual(0.2f, _audio.Music, 0.001f);
        Assert.AreEqual(0.1f, _audio.Sfx, 0.001f);

        _binder.Dispose();
    }

    [Test]
    public void LosingFocus_MutesOnlyWhenPicked()
    {
        SettingsService _settings = new();
        FakeAudio _audio = new();
        AudioSettingsBinder _binder = new(_settings, _audio);
        _binder.Start();

        _binder.SetFocused(false);
        Assert.AreEqual(1f, _audio.Music, 0.001f);

        _settings.SetMutedInBackground(true);
        Assert.AreEqual(0f, _audio.Music, 0.001f);
        Assert.AreEqual(0f, _audio.Sfx, 0.001f);

        _binder.SetFocused(true);
        Assert.AreEqual(1f, _audio.Music, 0.001f);
        Assert.AreEqual(1f, _audio.Sfx, 0.001f);

        _binder.Dispose();
    }
}
