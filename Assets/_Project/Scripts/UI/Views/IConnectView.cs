using R3;

// 협동 접속 화면. Host·Join 클릭과 입력한 참가 코드만 알리고, 안내 문구를 띄운다.
public interface IConnectView
{
    Observable<Unit> OnHostClicked { get; }

    /// <summary>Join을 누르면 코드 칸에 적은 글자를 그대로 보낸다.</summary>
    Observable<string> OnJoinClicked { get; }

    /// <summary>접속을 멈추고 창 닫기.</summary>
    Observable<Unit> OnBackClicked { get; }

    /// <summary>안내 문구(영어 원문)를 지금 언어로 띄운다.</summary>
    void ShowMessage(string _english);

    void Show();

    void Hide();
}
