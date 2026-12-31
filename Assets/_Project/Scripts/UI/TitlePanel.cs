using System;
using System.Globalization;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// 메인 화면 뷰(메뉴 REROOT/Build Title Scene이 만든다). 제목 아래 가운데 세로줄 메뉴와 이어하기 버튼의 저장 요약, 구석의 버전.
// 저장이 없으면 이어하기 버튼만 빠지고 나머지 줄은 그 자리로 올라온다(세로 배치가 맞춘다).
public class TitlePanel : MonoBehaviour, ITitleView
{
    private const string FELLED_FORMAT = "{0} / {1} trees";
    private const string PLAY_TIME_FORMAT = "Play time {0}";
    private const string VERSION_FORMAT = "v{0}";

    [SerializeField] private Button _continueButton;
    [SerializeField] private Button _newGameButton;
    [SerializeField] private Button _joinButton;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _creditsButton;
    [SerializeField] private Button _quitButton;
    [Header("저장 요약(이어하기 버튼 안)")]
    [SerializeField] private TMP_Text _felledText;
    [SerializeField] private TMP_Text _playTimeText;
    [SerializeField] private TMP_Text _moneyText;
    [SerializeField] private TMP_Text _seedText;
    [Tooltip("숲 진행 막대의 채워진 부분(오른쪽 앵커를 비율만큼 옮긴다)")]
    [SerializeField] private RectTransform _progressFill;
    [SerializeField] private TMP_Text _versionText;

    private ILocalizationService _localization;
    private IDisposable _languageSubscription;
    private TitleSaveSummary _save;

    public Observable<Unit> OnContinueClicked => _continueButton.OnClickAsObservable();
    public Observable<Unit> OnNewGameClicked => _newGameButton.OnClickAsObservable();
    public Observable<Unit> OnJoinClicked => _joinButton.OnClickAsObservable();
    public Observable<Unit> OnSettingsClicked => _settingsButton.OnClickAsObservable();
    public Observable<Unit> OnCreditsClicked => _creditsButton.OnClickAsObservable();
    public Observable<Unit> OnQuitClicked => _quitButton.OnClickAsObservable();

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        this._localization = _localization;
        LocalizedText.BindAll(this, _localization);
        _versionText.text = string.Format(VERSION_FORMAT, Application.version);
        // 언어가 바뀌면 저장 요약도 다시 번역한다.
        _languageSubscription = _localization.Language.Subscribe(_ => RefreshSave());
    }

    public void SetSave(TitleSaveSummary _save)
    {
        this._save = _save;
        _continueButton.gameObject.SetActive(_save != null);
        RefreshSave();
    }

    private void RefreshSave()
    {
        if (_save == null)
        {
            return;
        }

        _progressFill.anchorMax = new Vector2(_save.Ratio, 1f);
        _moneyText.text = ShortNumber.Format(_save.Money);
        _seedText.text = ShortNumber.Format(_save.Seeds);
        _felledText.text = Format(FELLED_FORMAT, Count(_save.Felled), Count(_save.Goal));
        _playTimeText.text = Format(PLAY_TIME_FORMAT, PlayTimeFormat.Format(_save.PlaySeconds));
    }

    private string Format(string _english, params object[] _values)
    {
        return _localization != null ? _localization.Format(_english, _values) : string.Format(_english, _values);
    }

    private static string Count(int _value) => _value.ToString("N0", CultureInfo.InvariantCulture);

    private void OnDestroy()
    {
        _languageSubscription?.Dispose();
    }
}
