using System.Globalization;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// 설정 창 뷰(메인 화면·협동 ESC 메뉴). 소리(전체·배경음·효과음·창 밖 음소거), 조작(감도·상하 반전·베기 방식·키), 화면(모드·그래픽·프레임 제한·시야각·밝기),
// 게임(화면 흔들림·언어), 기본값으로, 닫기. 무엇을 할지는 SettingsPresenter가 정한다.
public class SettingsPanel : MonoBehaviour, ISettingsView
{
    [Header("소리")]
    [SerializeField] private Slider _masterSlider;
    [SerializeField] private TMP_Text _masterText;
    [SerializeField] private Slider _musicSlider;
    [SerializeField] private TMP_Text _musicText;
    [SerializeField] private Slider _sfxSlider;
    [SerializeField] private TMP_Text _sfxText;
    [SerializeField] private Button _muteOnButton;
    [SerializeField] private Button _muteOffButton;
    [Header("조작")]
    [SerializeField] private Slider _sensitivitySlider;
    [SerializeField] private TMP_Text _sensitivityText;
    [SerializeField] private Button _invertOnButton;
    [SerializeField] private Button _invertOffButton;
    [SerializeField] private Button _chopHoldButton;
    [SerializeField] private Button _chopToggleButton;
    [SerializeField] private Button _keysButton;
    [Tooltip("키 설정 화면(이 창 안)")]
    [SerializeField] private KeyBindingPanel _keyPanel;
    [SerializeField] private Slider _fovSlider;
    [SerializeField] private TMP_Text _fovText;
    [SerializeField] private Slider _brightnessSlider;
    [SerializeField] private TMP_Text _brightnessText;
    [Header("화면 모드")]
    [SerializeField] private Button _fullscreenButton;
    [SerializeField] private Button _windowedButton;
    [Header("그래픽 품질")]
    [SerializeField] private Button _qualityLowButton;
    [SerializeField] private Button _qualityMediumButton;
    [SerializeField] private Button _qualityHighButton;
    [Header("프레임 제한")]
    [SerializeField] private Button _fps60Button;
    [SerializeField] private Button _fps120Button;
    [Tooltip("모니터 주사율까지")]
    [SerializeField] private Button _fpsMonitorButton;
    [Header("게임")]
    [SerializeField] private Button _shakeOnButton;
    [SerializeField] private Button _shakeOffButton;
    [SerializeField] private Button _englishButton;
    [SerializeField] private Button _koreanButton;
    [Header("공통")]
    [SerializeField] private Button _resetButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Color _selectedLanguageColor = new(0.95f, 0.78f, 0.4f);
    [SerializeField] private Color _languageColor = new(0.32f, 0.35f, 0.33f);
    [Tooltip("고른 버튼의 글자색. 금색 바탕에서 읽히게 어둡다.")]
    [SerializeField] private Color _selectedTextColor = new(0.1f, 0.11f, 0.09f);
    [SerializeField] private Color _textColor = new(0.93f, 0.92f, 0.86f);

    public Observable<float> OnMasterVolumeChanged => _masterSlider.onValueChanged.AsObservable();
    public Observable<float> OnMusicVolumeChanged => _musicSlider.onValueChanged.AsObservable();
    public Observable<float> OnSfxVolumeChanged => _sfxSlider.onValueChanged.AsObservable();
    public Observable<float> OnMouseSensitivityChanged => _sensitivitySlider.onValueChanged.AsObservable();
    public Observable<float> OnFieldOfViewChanged => _fovSlider.onValueChanged.AsObservable();
    public Observable<bool> OnInvertLookPicked => Picked(_invertOnButton, _invertOffButton);
    public Observable<bool> OnScreenShakePicked => Picked(_shakeOnButton, _shakeOffButton);
    public Observable<bool> OnFullscreenPicked => Picked(_fullscreenButton, _windowedButton);
    public Observable<bool> OnChopTogglePicked => Picked(_chopToggleButton, _chopHoldButton);
    public Observable<bool> OnBackgroundMutePicked => Picked(_muteOnButton, _muteOffButton);
    public Observable<float> OnBrightnessChanged => _brightnessSlider.onValueChanged.AsObservable();
    public Observable<Unit> OnKeysClicked => _keysButton.OnClickAsObservable();
    public Observable<Unit> OnResetClicked => _resetButton.OnClickAsObservable();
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

    /// <summary>키 설정 화면. LifetimeScope가 IKeyBindingView로 등록한다.</summary>
    public KeyBindingPanel KeyPanel => _keyPanel;

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        LocalizedText.BindAll(this, _localization);
    }

    public void Show()
    {
        // 키 설정 화면을 연 채 메뉴가 닫혔어도 다음에는 설정부터 보인다.
        _keyPanel.Hide();
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public void SetSettings(float _masterVolume, float _musicVolume, float _sfxVolume, Language _language)
    {
        DrawSlider(_masterSlider, _masterText, _masterVolume, Percent(_masterVolume));
        DrawSlider(_musicSlider, _musicText, _musicVolume, Percent(_musicVolume));
        DrawSlider(_sfxSlider, _sfxText, _sfxVolume, Percent(_sfxVolume));
        Paint(_englishButton, _language == Language.English);
        Paint(_koreanButton, _language == Language.Korean);
    }

    public void SetGraphics(int _frameLimit, GraphicsQuality _quality, bool _isFullscreen)
    {
        Paint(_fps60Button, _frameLimit == 60);
        Paint(_fps120Button, _frameLimit == 120);
        Paint(_fpsMonitorButton, _frameLimit == FrameRatePolicy.MONITOR);
        Paint(_qualityLowButton, _quality == GraphicsQuality.Low);
        Paint(_qualityMediumButton, _quality == GraphicsQuality.Medium);
        Paint(_qualityHighButton, _quality == GraphicsQuality.High);
        PaintPair(_fullscreenButton, _windowedButton, _isFullscreen);
    }

    public void SetControls(float _mouseSensitivity, bool _isLookInverted, float _fieldOfView, bool _hasScreenShake)
    {
        DrawSlider(_sensitivitySlider, _sensitivityText, _mouseSensitivity, _mouseSensitivity.ToString("0.00", CultureInfo.InvariantCulture));
        DrawSlider(_fovSlider, _fovText, _fieldOfView, _fieldOfView.ToString("0", CultureInfo.InvariantCulture));
        PaintPair(_invertOnButton, _invertOffButton, _isLookInverted);
        PaintPair(_shakeOnButton, _shakeOffButton, _hasScreenShake);
    }

    public void SetOptions(bool _isChopToggle, bool _isMutedInBackground, float _brightness)
    {
        PaintPair(_chopToggleButton, _chopHoldButton, _isChopToggle);
        PaintPair(_muteOnButton, _muteOffButton, _isMutedInBackground);
        DrawSlider(_brightnessSlider, _brightnessText, _brightness, Percent(_brightness));
    }

    // 슬라이더 이벤트를 다시 내보내지 않게 값만 바꾼다.
    private static void DrawSlider(Slider _slider, TMP_Text _label, float _value, string _text)
    {
        _slider.SetValueWithoutNotify(_value);
        _label.text = _text;
    }

    private static string Percent(float _volume) => Mathf.RoundToInt(_volume * 100f).ToString(CultureInfo.InvariantCulture) + "%";

    private static Observable<bool> Picked(Button _on, Button _off)
    {
        return Observable.Merge(_on.OnClickAsObservable().Select(_ => true), _off.OnClickAsObservable().Select(_ => false));
    }

    private void PaintPair(Button _on, Button _off, bool _isOn)
    {
        Paint(_on, _isOn);
        Paint(_off, !_isOn);
    }

    private void Paint(Button _button, bool _isSelected)
    {
        _button.image.color = _isSelected ? _selectedLanguageColor : _languageColor;
        TMP_Text _label = _button.GetComponentInChildren<TMP_Text>(true);
        _label.color = _isSelected ? _selectedTextColor : _textColor;
        _label.fontStyle = _isSelected ? FontStyles.Bold : FontStyles.Normal;
    }
}
