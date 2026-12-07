using R3;

// 협동 ESC 메뉴(계속하기·설정·나가기 버튼, 참가 코드 줄). 눌렀다는 것만 알리고, 보일지 말지는 LeavePresenter가 정한다.
public interface ILeaveView
{
    Observable<Unit> OnContinueClicked { get; }

    Observable<Unit> OnLeaveClicked { get; }

    Observable<Unit> OnSettingsClicked { get; }

    void SetVisible(bool _isVisible);

    /// <summary>방 참가 코드. 빈 문자열이면 코드 줄을 숨긴다. 가리기·보이기·복사는 뷰 안에서 끝난다.</summary>
    void SetJoinCode(string _code);
}
