using R3;

// 협동 나가기 버튼. 눌렀다는 것만 알리고, 보일지 말지는 LeavePresenter가 정한다.
public interface ILeaveView
{
    Observable<Unit> OnLeaveClicked { get; }

    void SetVisible(bool _isVisible);
}
