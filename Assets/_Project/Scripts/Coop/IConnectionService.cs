using R3;

// 협동 접속(참가 코드, Unity Relay). 호스트 열기·참가·나가기와 접속 결과, 이 방의 참가 코드를 알린다.
public interface IConnectionService
{
    /// <summary>내가 접속을 마쳤을 때(호스트는 열자마자, 참가자는 승인되면).</summary>
    Observable<Unit> OnConnected { get; }

    /// <summary>접속이 끊기거나 실패했을 때. 이유 문구는 영어 원문(화면이 번역한다).</summary>
    Observable<string> OnDisconnected { get; }

    /// <summary>지금 방의 참가 코드(호스트는 받은 코드, 참가자는 적은 코드). 접속 전·끊긴 뒤에는 빈 문자열.</summary>
    ReadOnlyReactiveProperty<string> JoinCode { get; }

    /// <summary>내가 방을 연 호스트인지.</summary>
    bool IsHost { get; }

    void StartHost();

    /// <summary>접속 화면에 적은 참가 코드로 참가한다(대소문자·공백·하이픈은 무시).</summary>
    void StartClient(string _input);

    void Shutdown();
}
