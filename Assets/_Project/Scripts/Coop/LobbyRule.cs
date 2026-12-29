// 협동 방 인원 규칙(순수 계산). 접속 인원에는 호스트도 들어간다.
public static class LobbyRule
{
    /// <summary>지금 접속 인원이 최대 인원보다 적으면 한 명 더 받을 수 있다.</summary>
    public static bool CanJoin(int _connectedCount, int _maxPlayers)
    {
        return _connectedCount < _maxPlayers;
    }
}
