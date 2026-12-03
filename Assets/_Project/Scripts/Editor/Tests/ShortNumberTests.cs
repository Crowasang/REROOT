using NUnit.Framework;

// 좁은 칸(목재 표시, 노드 비용)에 들어가게 큰 수를 줄여 쓴다.
public class ShortNumberTests
{
    [TestCase(0, "0")]
    [TestCase(1240, "1,240")]
    [TestCase(999999, "999,999")]
    [TestCase(1000000, "1M")]
    [TestCase(1250000, "1.25M")]
    [TestCase(1999999, "1.99M")]
    [TestCase(17600000, "17.6M")]
    [TestCase(220000000, "220M")]
    [TestCase(1500000000, "1.5B")]
    [TestCase(-5, "-5")]
    public void Format(long _value, string _expected)
    {
        Assert.AreEqual(_expected, ShortNumber.Format(_value));
    }
}
