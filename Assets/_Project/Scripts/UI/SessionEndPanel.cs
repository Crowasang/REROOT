using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 세션 결과 창 뷰
public class SessionEndPanel : MonoBehaviour, ISessionEndView
{
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _woodGainedText;
    [SerializeField] private Button _continueButton;

    public Observable<Unit> OnContinue => _continueButton.OnClickAsObservable();

    public void Show(SessionResult _result)
    {
        _titleText.text = GetTitle(_result.Reason);
        _woodGainedText.text = $"Wood +{_result.WoodGained}";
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
