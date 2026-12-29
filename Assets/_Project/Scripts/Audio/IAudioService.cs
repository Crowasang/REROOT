using UnityEngine;

// 소리를 내는 창구. 무엇을 언제 틀지는 씬의 소리 담당(협동은 CoopSoundPresenter)이 정하고, 이 인터페이스는 어떻게 틀지만 맡는다.
public interface IAudioService
{
    // 화면 전체에 같은 크기로 들리는 소리(내 휘두르기, 돈, 강화 구매).
    void PlaySfx(SoundId _id);

    // 그 위치에서 나는 소리. 멀수록 작게 들린다(나무 찍기·쓰러짐, 분쇄기 투입).
    void PlaySfxAt(SoundId _id, Vector3 _position);

    // 이미 같은 곡이 나오고 있으면 처음부터 다시 틀지 않는다.
    void PlayMusic(MusicId _id);

    void StopMusic();

    // ESC 메뉴처럼 잠깐 음악을 낮출 때 쓴다.
    void SetMusicDucked(bool _isDucked);

    // 0~1. 설정 값은 AudioSettingsBinder가 넣어 준다.
    void SetSfxVolume(float _volume);

    void SetMusicVolume(float _volume);
}
