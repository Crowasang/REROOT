using VContainer.Unity;

// 메인 화면 배경음을 튼다. 협동 씬에 들어가면 CoopSoundPresenter가 숲 배경음으로 바꾼다.
public sealed class TitleSoundPresenter : IStartable
{
    private readonly IAudioService _audio;

    public TitleSoundPresenter(IAudioService _audio)
    {
        this._audio = _audio;
    }

    public void Start()
    {
        _audio.SetMusicDucked(false);
        _audio.PlayMusic(MusicId.Title);
    }
}
