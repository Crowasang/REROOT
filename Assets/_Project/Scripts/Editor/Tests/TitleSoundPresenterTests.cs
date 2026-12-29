using NUnit.Framework;
using UnityEngine;

// 메인 화면에 들어오면 메인 화면 전용 배경음이 나온다(협동 씬의 숲 배경음과 다른 곡).
public class TitleSoundPresenterTests
{
    private sealed class FakeAudio : IAudioService
    {
        public MusicId? Music;

        public void PlaySfx(SoundId _id) { }

        public void PlaySfxAt(SoundId _id, Vector3 _position) { }

        public void PlayMusic(MusicId _id) => Music = _id;

        public void StopMusic() => Music = null;

        public void SetMusicDucked(bool _isDucked) { }

        public void SetSfxVolume(float _volume) { }

        public void SetMusicVolume(float _volume) { }
    }

    [Test]
    public void Start_PlaysTitleMusic()
    {
        FakeAudio _audio = new();

        new TitleSoundPresenter(_audio).Start();

        Assert.AreEqual(MusicId.Title, _audio.Music);
    }
}
