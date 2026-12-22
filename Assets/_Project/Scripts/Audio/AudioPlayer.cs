using System.Collections.Generic;
using UnityEngine;
using VContainer;

// 실제로 소리를 내는 씬 오브젝트. 배경음 1채널과 효과음 여러 채널을 돌려 쓴다.
// 언제 무엇을 틀지는 모르고, IAudioService로 요청받은 대로만 튼다.
public class AudioPlayer : MonoBehaviour, IAudioService
{
    private const float DUCKED_MUSIC_RATIO = 0.35f;

    [Tooltip("동시에 낼 수 있는 효과음 수. 모자라면 가장 오래된 채널부터 끊고 쓴다.")]
    [SerializeField, Min(1)] private int _sfxVoices = 12;
    [Tooltip("동시에 낼 수 있는 위치 소리(3D) 수.")]
    [SerializeField, Min(1)] private int _spatialVoices = 16;

    private readonly Dictionary<SoundId, float> _lastPlayTime = new();
    private SoundLibrary _library;
    private AudioSource _musicSource;
    private AudioSource[] _sfxSources;
    private int _nextSfxIndex;
    private AudioSource[] _spatialSources;
    private VoicePicker _spatialPicker;
    private MusicId? _currentMusic;
    private float _currentMusicBaseVolume = 1f;
    private float _sfxVolume = 1f;
    private float _musicVolume = 1f;
    private bool _isMusicDucked;

    private void Awake()
    {
        _musicSource = CreateSource("Music");
        _musicSource.loop = true;

        _sfxSources = new AudioSource[_sfxVoices];
        for (int _i = 0; _i < _sfxVoices; _i++)
        {
            _sfxSources[_i] = CreateSource($"Sfx_{_i:00}");
        }

        // 위치 소리는 채널이 그 자리로 옮겨 가서 난다. 거리에 따라 곧게 줄어 멀리 있는 팀원 소리가 묻힌다.
        _spatialSources = new AudioSource[_spatialVoices];
        _spatialPicker = new VoicePicker(_spatialVoices);
        for (int _i = 0; _i < _spatialVoices; _i++)
        {
            AudioSource _source = CreateSource($"Spatial_{_i:00}");
            _source.spatialBlend = 1f;
            _source.rolloffMode = AudioRolloffMode.Linear;
            _source.dopplerLevel = 0f;
            _spatialSources[_i] = _source;
        }
    }

    [Inject]
    public void Construct(SoundLibrary _library)
    {
        this._library = _library;
        _library?.PreloadSfx();
    }

    public void PlaySfx(SoundId _id)
    {
        if (!TryTake(_id, out SoundLibrary.SfxEntry _entry))
        {
            return;
        }

        AudioSource _source = _sfxSources[_nextSfxIndex];
        _nextSfxIndex = (_nextSfxIndex + 1) % _sfxSources.Length;
        Play(_source, _entry, PickClip(_entry));
    }

    public void PlaySfxAt(SoundId _id, Vector3 _position)
    {
        if (!TryTake(_id, out SoundLibrary.SfxEntry _entry))
        {
            return;
        }

        AudioClip _clip = PickClip(_entry);
        AudioSource _source = _spatialSources[_spatialPicker.Take(Time.unscaledTime, _entry.HoldsVoice ? _clip.length : 0f)];
        _source.transform.position = _position;
        _source.minDistance = _library.SpatialMinDistance;
        _source.maxDistance = Mathf.Max(_library.SpatialMinDistance + 0.1f, _library.SpatialMaxDistance);
        Play(_source, _entry, _clip);
    }

    // 소리가 연결돼 있고 너무 잦지 않을 때만 튼다.
    private bool TryTake(SoundId _id, out SoundLibrary.SfxEntry _entry)
    {
        if (_library == null || !_library.TryGetSfx(_id, out _entry) || _entry.Clips.Count == 0)
        {
            _entry = null;
            return false;
        }

        // 일시정지 중에도 UI 소리는 나야 하므로 게임 시간이 아닌 실제 시간으로 잰다.
        float _now = Time.unscaledTime;
        if (_lastPlayTime.TryGetValue(_id, out float _last) && _now - _last < _entry.MinInterval)
        {
            return false;
        }

        _lastPlayTime[_id] = _now;
        return true;
    }

    private static AudioClip PickClip(SoundLibrary.SfxEntry _entry)
    {
        return _entry.Clips[Random.Range(0, _entry.Clips.Count)];
    }

    private void Play(AudioSource _source, SoundLibrary.SfxEntry _entry, AudioClip _clip)
    {
        _source.pitch = 1f + Random.Range(-_entry.PitchVariation, _entry.PitchVariation);
        _source.PlayOneShot(_clip, _entry.Volume * _sfxVolume);
    }

    public void PlayMusic(MusicId _id)
    {
        if (_currentMusic == _id && _musicSource.isPlaying)
        {
            return;
        }

        if (_library == null || !_library.TryGetMusic(_id, out SoundLibrary.MusicEntry _entry) || _entry.Clip == null)
        {
            return;
        }

        _currentMusic = _id;
        _currentMusicBaseVolume = _entry.Volume;
        _musicSource.clip = _entry.Clip;
        ApplyMusicVolume();
        _musicSource.Play();
    }

    public void StopMusic()
    {
        _currentMusic = null;
        _musicSource.Stop();
    }

    public void SetMusicDucked(bool _isDucked)
    {
        _isMusicDucked = _isDucked;
        ApplyMusicVolume();
    }

    public void SetSfxVolume(float _volume)
    {
        _sfxVolume = Mathf.Clamp01(_volume);
    }

    public void SetMusicVolume(float _volume)
    {
        _musicVolume = Mathf.Clamp01(_volume);
        ApplyMusicVolume();
    }

    private AudioSource CreateSource(string _sourceName)
    {
        var _child = new GameObject(_sourceName);
        _child.transform.SetParent(transform, false);

        AudioSource _source = _child.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.spatialBlend = 0f;
        return _source;
    }

    private void ApplyMusicVolume()
    {
        float _duck = _isMusicDucked ? DUCKED_MUSIC_RATIO : 1f;
        _musicSource.volume = _currentMusicBaseVolume * _musicVolume * _duck;
    }
}
