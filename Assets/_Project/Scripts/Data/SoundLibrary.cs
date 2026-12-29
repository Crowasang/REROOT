using System;
using System.Collections.Generic;
using UnityEngine;

// 소리 종류(SoundId, MusicId)와 실제 소리 파일·볼륨을 잇는 표. 소리를 바꿀 때는 이 에셋만 고친다.
[CreateAssetMenu(fileName = "SoundLibrary", menuName = "REROOT/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    [Serializable]
    public class SfxEntry
    {
        [SerializeField] private SoundId _id;
        [Tooltip("여러 개를 넣으면 틀 때마다 무작위로 하나를 고른다. 반복되는 소리가 덜 단조롭다.")]
        [SerializeField] private AudioClip[] _clips;
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;
        [Tooltip("틀 때마다 음높이를 이 범위 안에서 무작위로 흔든다. 0이면 그대로.")]
        [SerializeField, Range(0f, 0.3f)] private float _pitchVariation = 0.05f;
        [Tooltip("같은 소리가 이 시간(초) 안에 또 오면 무시한다. 여러 나무를 한 번에 칠 때 소리가 겹쳐 커지는 것을 막는다.")]
        [SerializeField] private float _minInterval = 0.03f;
        [Tooltip("위치 소리가 끝날 때까지 채널을 지킨다. 나무가 한꺼번에 쓰러져도 묻히면 안 되는 긴 스킬 소리에 켠다.")]
        [SerializeField] private bool _holdsVoice;

        public SoundId Id => _id;
        public IReadOnlyList<AudioClip> Clips => _clips;
        public float Volume => _volume;
        public float PitchVariation => _pitchVariation;
        public float MinInterval => _minInterval;
        public bool HoldsVoice => _holdsVoice;
    }

    [Serializable]
    public class MusicEntry
    {
        [SerializeField] private MusicId _id;
        [SerializeField] private AudioClip _clip;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.5f;

        public MusicId Id => _id;
        public AudioClip Clip => _clip;
        public float Volume => _volume;
    }

    [SerializeField] private SfxEntry[] _sfx;
    [SerializeField] private MusicEntry[] _music;

    [Header("위치에서 나는 소리(3D)")]
    [Tooltip("이 거리(m)까지는 원래 크기로 들린다.")]
    [SerializeField, Min(0.1f)] private float _spatialMinDistance = 4f;
    [Tooltip("이 거리(m)에서 소리가 사라진다. 그 사이는 거리에 따라 줄어든다.")]
    [SerializeField, Min(1f)] private float _spatialMaxDistance = 45f;

    public float SpatialMinDistance => _spatialMinDistance;
    public float SpatialMaxDistance => _spatialMaxDistance;

    /// <summary>효과음을 미리 읽어 둔다. 처음 나는 순간 파일을 읽느라 화면이 멈칫하지 않게 게임을 켤 때 부른다.</summary>
    public void PreloadSfx()
    {
        foreach (SfxEntry _entry in _sfx)
        {
            foreach (AudioClip _clip in _entry.Clips)
            {
                if (_clip != null)
                {
                    _clip.LoadAudioData();
                }
            }
        }
    }

    public bool TryGetSfx(SoundId _id, out SfxEntry _entry)
    {
        foreach (SfxEntry _candidate in _sfx)
        {
            if (_candidate.Id == _id)
            {
                _entry = _candidate;
                return true;
            }
        }

        _entry = null;
        return false;
    }

    public bool TryGetMusic(MusicId _id, out MusicEntry _entry)
    {
        foreach (MusicEntry _candidate in _music)
        {
            if (_candidate.Id == _id)
            {
                _entry = _candidate;
                return true;
            }
        }

        _entry = null;
        return false;
    }
}
