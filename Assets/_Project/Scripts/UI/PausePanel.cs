using R3;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// 일시정지(설정) 창 뷰. ESC로 열린다. 계속하기·강화하러 가기와 볼륨·언어 설정이 있다.
// 버튼과 슬라이더를 알리기만 하고, 무엇을 할지는 UIManager가 정한다.
public class PausePanel : MonoBehaviour, IPauseView
{
    [SerializeField] private Button _leaveButton;
    [SerializeField] private Button _resumeButton;

    [Header("설정")]
    [SerializeField] private Slider _musicSlider;
    [SerializeField] private Slider _sfxSlider;
    [SerializeField] private Button _englishButton;
    [SerializeField] private Button _koreanButton;
    [SerializeField] private Color _selectedLanguageColor = new(0.95f, 0.78f, 0.4f);
    [SerializeField] private Color _languageColor = new(0.32f, 0.35f, 0.33f);

    public Observable<Unit> OnLeave => _leaveButton.OnClickAsObservable();
    public Observable<Unit> OnResume => _resumeButton.OnClickAsObservable();
    public Observable<float> OnMusicVolumeChanged => _musicSlider.onValueChanged.AsObservable();
    public Observable<float> OnSfxVolumeChanged => _sfxSlider.onValueChanged.AsObservable();

    public Observable<Language> OnLanguagePicked => Observable.Merge(
        _englishButton.OnClickAsObservable().Select(_ => Language.English),
        _koreanButton.OnClickAsObservable().Select(_ => Language.Korean));

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        LocalizedText.BindAll(this, _localization);
    }

    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public void SetSettings(float _musicVolume, float _sfxVolume, Language _language)
    {
        // 슬라이더 이벤트를 다시 내보내지 않게 값만 바꾼다.
        _musicSlider.SetValueWithoutNotify(_musicVolume);
        _sfxSlider.SetValueWithoutNotify(_sfxVolume);
        _englishButton.image.color = _language == Language.English ? _selectedLanguageColor : _languageColor;
        _koreanButton.image.color = _language == Language.Korean ? _selectedLanguageColor : _languageColor;
    }
}
