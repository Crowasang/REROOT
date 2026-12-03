using R3;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// 협동 나가기 버튼 뷰. 버튼 하나. 무엇을 할지는 LeavePresenter가 정한다.
public class LeavePanel : MonoBehaviour, ILeaveView
{
    [SerializeField] private Button _leaveButton;

    public Observable<Unit> OnLeaveClicked => _leaveButton.OnClickAsObservable();

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        LocalizedText.BindAll(this, _localization);
    }

    public void SetVisible(bool _isVisible)
    {
        gameObject.SetActive(_isVisible);
    }
}
