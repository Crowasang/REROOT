using NUnit.Framework;

// 엔딩 창의 플레이 시간 글자: 1시간 이상이면 "2h 05m", 아니면 "45m 03s".
public class PlayTimeFormatTests
{
    [Test]
    public void Format_Hours()
    {
        Assert.AreEqual("2h 05m", PlayTimeFormat.Format(2 * 3600 + 5 * 60 + 59));
    }

    [Test]
    public void Format_UnderHour()
    {
        Assert.AreEqual("45m 03s", PlayTimeFormat.Format(45 * 60 + 3.9));
    }

    [Test]
    public void Format_Negative_Zero()
    {
        Assert.AreEqual("0m 00s", PlayTimeFormat.Format(-10));
    }
}
