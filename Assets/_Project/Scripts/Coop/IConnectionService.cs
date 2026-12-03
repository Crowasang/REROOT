using R3;

// 협동 접속(직접 IP). 호스트 열기·참가·나가기와 접속 결과를 알린다.
public interface IConnectionService
{
    /// <summary>내가 접속을 마쳤을 때(호스트는 열자마자, 참가자는 승인되면).</summary>
    Observable<Unit> OnConnected { get; }

    /// <summary>접속이 끊기거나 실패했을 때. 이유 문구는 영어 원문(화면이 번역한다).</summary>
    Observable<string> OnDisconnected { get; }

    void StartHost();

    /// <summary>접속 화면에 적은 주소("IP" 또는 "IP:포트", 비우면 이 컴퓨터)로 참가한다.</summary>
    void StartClient(string _input);

    void Shutdown();
}
