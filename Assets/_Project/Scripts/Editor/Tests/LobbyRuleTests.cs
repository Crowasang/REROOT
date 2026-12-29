using NUnit.Framework;

// 방 인원 제한: 접속 인원(호스트 포함)이 최대 인원보다 적을 때만 새 참가자를 받는다.
public class LobbyRuleTests
{
    [TestCase(1, 4, true)]
    [TestCase(3, 4, true)]
    [TestCase(4, 4, false)]
    [TestCase(5, 4, false)]
    public void CanJoin(int _connected, int _max, bool _expected)
    {
        Assert.AreEqual(_expected, LobbyRule.CanJoin(_connected, _max));
    }
}
