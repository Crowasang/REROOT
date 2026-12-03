using NUnit.Framework;

// 접속 화면에 적은 주소를 IP와 포트로 나눈다. 비우면 이 컴퓨터, 포트가 이상하면 기본 포트.
public class DirectIpAddressTests
{
    [TestCase("", "127.0.0.1", 7777)]
    [TestCase("  ", "127.0.0.1", 7777)]
    [TestCase("192.168.0.5", "192.168.0.5", 7777)]
    [TestCase("192.168.0.5:9000", "192.168.0.5", 9000)]
    [TestCase("192.168.0.5:abc", "192.168.0.5", 7777)]
    public void Parse(string _input, string _address, int _port)
    {
        DirectIpAddress.Parse(_input, 7777, out string _a, out ushort _p);
        Assert.AreEqual(_address, _a);
        Assert.AreEqual(_port, _p);
    }
}
