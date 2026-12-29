using System.Collections.Generic;
using UnityEngine;

// 테스트용 소리 창구. 무엇을 틀었는지만 적는다.
public sealed class FakeAudioService : IAudioService
{
    public readonly List<SoundId> Played = new();
    public readonly List<(SoundId Id, Vector3 Position)> PlayedAt = new();
    public MusicId? Music;

    public void PlaySfx(SoundId _id) => Played.Add(_id);
    public void PlaySfxAt(SoundId _id, Vector3 _position) => PlayedAt.Add((_id, _position));
    public void PlayMusic(MusicId _id) => Music = _id;
    public void StopMusic() => Music = null;
    public void SetMusicDucked(bool _isDucked) { }
    public void SetSfxVolume(float _volume) { }
    public void SetMusicVolume(float _volume) { }
}
