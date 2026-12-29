// 접속이 끊긴 이유 문구 고르기(순수 계산). 문구는 영어 원문이고 화면이 번역한다.
// NGO는 끊길 때마다 "[Disconnect Event]..." 같은 디버그 문구를 이유로 채우므로, 호스트가 일부러 보낸 이유만 그대로 쓴다.
public static class CoopDisconnectReason
{
    public const string SERVER_FULL = "Server is full";
    public const string HOST_LEFT = "Host left";
    // 게임하던 중 내 인터넷이나 중계 서버(Relay)와의 연결이 끊김(호스트도 겪는다)
    public const string CONNECTION_LOST = "Connection lost";
    public const string CONNECT_FAILED = "Could not connect";
    public const string WRONG_CODE = "Wrong code";
    // Unity Gaming Services에 로그인하지 못함(Unity Cloud 프로젝트 연결이 없거나 인터넷이 없음)
    public const string SERVICE_UNAVAILABLE = "Online service unavailable";

    // 내가 직접 나갔을 때: 보여 줄 안내가 없다.
    public const string LOCAL_LEFT = "";

    /// <summary>호스트가 보낸 이유면 그대로, 아니면 접속했던 적이 있으면 "Host left", 없으면 "Could not connect".</summary>
    public static string Choose(string _rawReason, bool _wasConnected)
    {
        if (_rawReason == SERVER_FULL)
        {
            return _rawReason;
        }

        return _wasConnected ? HOST_LEFT : CONNECT_FAILED;
    }
}
