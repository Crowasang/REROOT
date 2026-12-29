using R3;

// 협동 접속 화면. Host·Join 클릭과 입력한 참가 코드만 알리고, 안내 문구를 띄운다.
public interface IConnectView
{
    Observable<Unit> OnHostClicked { get; }

    /// <summary>Join을 누르면 코드 칸에 적은 글자를 그대로 보낸다.</summary>
    Observable<string> OnJoinClicked { get; }

    /// <summary>접속을 멈추고 창 닫기.</summary>
    Observable<Unit> OnBackClicked { get; }

    /// <summary>New Game(처음부터) 버튼. 확인 창을 띄울지는 발표자가 정한다.</summary>
    Observable<Unit> OnNewGameClicked { get; }

    /// <summary>확인 창의 Start.</summary>
    Observable<Unit> OnNewGameConfirmed { get; }

    /// <summary>확인 창의 Cancel.</summary>
    Observable<Unit> OnNewGameCancelled { get; }

    /// <summary>세이브가 있으면 호스트 버튼을 "Continue"로 바꾸고 New Game을 보인다. 없으면 "Host" 하나.</summary>
    void SetHasSave(bool _hasSave);

    void ShowNewGameConfirm();

    void HideNewGameConfirm();

    /// <summary>안내 문구(영어 원문)를 지금 언어로 띄운다.</summary>
    void ShowMessage(string _english);

    void Show();

    void Hide();
}
