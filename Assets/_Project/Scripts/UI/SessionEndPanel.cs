using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// 세션 결과 창 뷰
public class SessionEndPanel : MonoBehaviour, ISessionEndView
{
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _woodGainedText;
    [SerializeField] private Button _continueButton;

    private ILocalizationService _localization;

    public Observable<Unit> OnContinue => _continueButton.OnClickAsObservable();

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        this._localization = _localization;
        LocalizedText.BindAll(this, _localization);
    }

    public void Show(SessionResult _result)
    {
        _titleText.text = _localization.Text(GetTitle(_result.Reason));
        _woodGainedText.text = _localization.Format("Wood +{0}", _result.WoodGained.ToString("N0"));
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        // 씬이 내려가며 이미 파괴된 뒤에 불릴 수 있다.
        if (this == null)
        {
            return;
        }

        gameObject.SetActive(false);
    }

    private static string GetTitle(SessionEndReason _reason)
    {
        return _reason switch
        {
            SessionEndReason.Cleared => "Forest Cleared!",
            SessionEndReason.Left => "Left the Forest",
            _ => "Time's Up",
        };
    }
}
