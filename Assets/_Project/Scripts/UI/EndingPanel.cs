using R3;
using UnityEngine;
using UnityEngine.UI;

// 엔딩 화면 뷰(임시). 연출은 나중에 붙인다.
public class EndingPanel : MonoBehaviour, IEndingView
{
    [SerializeField] private Button _backButton;
    [SerializeField] private Button _quitButton;

    public Observable<Unit> OnBackClicked => _backButton.OnClickAsObservable();
    public Observable<Unit> OnQuitClicked => _quitButton.OnClickAsObservable();

    [VContainer.Inject]
    public void Construct(ILocalizationService _localization)
    {
        LocalizedText.BindAll(this, _localization);
    }
}
