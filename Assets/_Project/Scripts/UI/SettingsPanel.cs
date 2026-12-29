using R3;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// 설정 창 뷰(메인 화면·협동 ESC 메뉴). 음악·효과음 볼륨, 언어(English / 한국어), 프레임 제한, 그래픽 품질, 닫기. 무엇을 할지는 SettingsPresenter가 정한다.
public class SettingsPanel : MonoBehaviour, ISettingsView
{
    [SerializeField] private Slider _musicSlider;
    [SerializeField] private Slider _sfxSlider;
    [SerializeField] private Button _englishButton;
    [SerializeField] private Button _koreanButton;
    [Header("프레임 제한")]
    [SerializeField] private Button _fps60Button;
    [SerializeField] private Button _fps120Button;
    [Tooltip("모니터 주사율까지")]
    [SerializeField] private Button _fpsMonitorButton;
    [Header("그래픽 품질")]
    [SerializeField] private Button _qualityLowButton;
    [SerializeField] private Button _qualityMediumButton;
    [SerializeField] private Button _qualityHighButton;
    [Header("공통")]
    [SerializeField] private Button _closeButton;
    [SerializeField] private Color _selectedLanguageColor = new(0.95f, 0.78f, 0.4f);
    [SerializeField] private Color _languageColor = new(0.32f, 0.35f, 0.33f);

    public Observable<float> OnMusicVolumeChanged => _musicSlider.onValueChanged.AsObservable();
    public Observable<float> OnSfxVolumeChanged => _sfxSlider.onValueChanged.AsObservable();
    public Observable<Unit> OnCloseClicked => _closeButton.OnClickAsObservable();

    public Observable<Language> OnLanguagePicked => Observable.Merge(
        _englishButton.OnClickAsObservable().Select(_ => Language.English),
        _koreanButton.OnClickAsObservable().Select(_ => Language.Korean));

    public Observable<int> OnFrameLimitPicked => Observable.Merge(
        _fps60Button.OnClickAsObservable().Select(_ => 60),
        _fps120Button.OnClickAsObservable().Select(_ => 120),
        _fpsMonitorButton.OnClickAsObservable().Select(_ => FrameRatePolicy.MONITOR));

    public Observable<GraphicsQuality> OnQualityPicked => Observable.Merge(
        _qualityLowButton.OnClickAsObservable().Select(_ => GraphicsQuality.Low),
        _qualityMediumButton.OnClickAsObservable().Select(_ => GraphicsQuality.Medium),
        _qualityHighButton.OnClickAsObservable().Select(_ => GraphicsQuality.High));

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
        Paint(_englishButton, _language == Language.English);
        Paint(_koreanButton, _language == Language.Korean);
    }

    public void SetGraphics(int _frameLimit, GraphicsQuality _quality)
    {
        Paint(_fps60Button, _frameLimit == 60);
        Paint(_fps120Button, _frameLimit == 120);
        Paint(_fpsMonitorButton, _frameLimit == FrameRatePolicy.MONITOR);
        Paint(_qualityLowButton, _quality == GraphicsQuality.Low);
        Paint(_qualityMediumButton, _quality == GraphicsQuality.Medium);
        Paint(_qualityHighButton, _quality == GraphicsQuality.High);
    }

    private void Paint(Button _button, bool _isSelected)
    {
        _button.image.color = _isSelected ? _selectedLanguageColor : _languageColor;
    }
}
