using NUnit.Framework;

// 참가 코드 표시: 방송 화면에 코드가 그대로 보이지 않도록 기본은 가린다.
public class JoinCodeDisplayTests
{
    [Test]
    public void Hidden_MasksEveryCharacter()
    {
        Assert.AreEqual("******", JoinCodeDisplay.Format("K7Q2XM", false));
    }

    [Test]
    public void Revealed_ShowsCode()
    {
        Assert.AreEqual("K7Q2XM", JoinCodeDisplay.Format("K7Q2XM", true));
    }

    [TestCase(null)]
    [TestCase("")]
    public void Empty_ReturnsEmpty(string _code)
    {
        Assert.AreEqual(string.Empty, JoinCodeDisplay.Format(_code, false));
        Assert.AreEqual(string.Empty, JoinCodeDisplay.Format(_code, true));
    }
}
