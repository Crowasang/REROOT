using R3;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// 메인 화면의 설정 창 뷰. 음악·효과음 볼륨, 언어(English / 한국어), 닫기. 무엇을 할지는 TitlePresenter가 정한다.
public class SettingsPanel : MonoBehaviour, ISettingsView
{
    [SerializeField] private Slider _musicSlider;
    [SerializeField] private Slider _sfxSlider;
    [SerializeField] private Button _englishButton;
    [SerializeField] private Button _koreanButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Color _selectedLanguageColor = new(0.95f, 0.78f, 0.4f);
    [SerializeField] private Color _languageColor = new(0.32f, 0.35f, 0.33f);

    public Observable<float> OnMusicVolumeChanged => _musicSlider.onValueChanged.AsObservable();
    public Observable<float> OnSfxVolumeChanged => _sfxSlider.onValueChanged.AsObservable();
    public Observable<Unit> OnCloseClicked => _closeButton.OnClickAsObservable();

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
