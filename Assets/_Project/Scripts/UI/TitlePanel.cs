using R3;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// 메인 화면 뷰. 게임 제목과 협동 플레이·설정·종료 버튼. 무엇을 할지는 TitlePresenter가 정한다.
public class TitlePanel : MonoBehaviour, ITitleView
{
    [SerializeField] private Button _coopButton;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _quitButton;

    public Observable<Unit> OnCoopClicked => _coopButton.OnClickAsObservable();
    public Observable<Unit> OnSettingsClicked => _settingsButton.OnClickAsObservable();
    public Observable<Unit> OnQuitClicked => _quitButton.OnClickAsObservable();

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        LocalizedText.BindAll(this, _localization);
    }
}
