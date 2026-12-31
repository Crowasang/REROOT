using R3;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// 메인 화면의 "만든 사람들" 창(메뉴 REROOT/Build Title Scene이 만든다). 줄은 엔딩 크레딧과 같고(CreditsPanelBuilder), 직접 굴려 본다.
public class TitleCreditsPanel : MonoBehaviour, ITitleCreditsView
{
    [SerializeField] private Button _closeButton;
    [SerializeField] private ScrollRect _scroll;

    public Observable<Unit> OnCloseClicked => _closeButton.OnClickAsObservable();

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        LocalizedText.BindAll(this, _localization);
    }

    public void Show()
    {
        gameObject.SetActive(true);
        _scroll.verticalNormalizedPosition = 1f;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
