using NUnit.Framework;

// 접속이 끊긴 이유 고르기: 호스트가 일부러 보낸 이유만 그대로 쓰고, NGO 디버그 문구나 빈 칸은 상황에 맞는 문구로 바꾼다.
public class CoopDisconnectReasonTests
{
    private const string NGO_DEBUG = "[Disconnect Event][Client-1][TransportClientId-0][ConnectionClosed] Disconnected.";

    [TestCase("Server is full", true, "Server is full")]
    [TestCase("Server is full", false, "Server is full")]
    [TestCase(NGO_DEBUG, true, "Host left")]
    [TestCase(NGO_DEBUG, false, "Could not connect")]
    [TestCase("", true, "Host left")]
    [TestCase("", false, "Could not connect")]
    [TestCase(null, false, "Could not connect")]
    public void Choose(string _raw, bool _wasConnected, string _expected)
    {
        Assert.AreEqual(_expected, CoopDisconnectReason.Choose(_raw, _wasConnected));
    }
}
