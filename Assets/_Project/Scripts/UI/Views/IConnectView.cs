using R3;

// 메인 화면 위에 뜨는 접속 창. 참가 코드 창, 접속 안내 창, 처음부터 확인 창 가운데 하나만 보인다.
public interface IConnectView
{
    /// <summary>참가 버튼을 누르면 코드 칸에 적은 글자를 그대로 보낸다.</summary>
    Observable<string> OnJoinClicked { get; }

    /// <summary>접속을 멈추고 창 닫기.</summary>
    Observable<Unit> OnBackClicked { get; }

    /// <summary>처음부터 확인 창의 Start.</summary>
    Observable<Unit> OnNewGameConfirmed { get; }

    /// <summary>처음부터 확인 창의 Cancel.</summary>
    Observable<Unit> OnNewGameCancelled { get; }

    /// <summary>참가 코드를 적는 창을 연다.</summary>
    void ShowJoin();

    /// <summary>안내 문구와 Back만 있는 창을 연다(방 여는 중, 끊긴 이유).</summary>
    void ShowStatus();

    void ShowNewGameConfirm();

    /// <summary>안내 문구(영어 원문)를 지금 언어로 띄운다.</summary>
    void ShowMessage(string _english);

    void Hide();
}
