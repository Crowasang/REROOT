using NUnit.Framework;

// 좁은 칸(목재 표시, 노드 비용)에 들어가게 큰 수를 줄여 쓴다.
public class ShortNumberTests
{
    [TestCase(0, "0")]
    [TestCase(999, "999")]
    [TestCase(1000, "1K")]
    [TestCase(1240, "1.24K")]
    [TestCase(1249, "1.24K")]
    [TestCase(18865, "18.8K")]
    [TestCase(188650, "188K")]
    [TestCase(999999, "999K")]
    [TestCase(1000000, "1M")]
    [TestCase(1250000, "1.25M")]
    [TestCase(1999999, "1.99M")]
    [TestCase(17650000, "17.6M")]
    [TestCase(220000000, "220M")]
    [TestCase(1500000000, "1.5B")]
    [TestCase(-5, "-5")]
    [TestCase(-1240, "-1.24K")]
    public void Format(long _value, string _expected)
    {
        Assert.AreEqual(_expected, ShortNumber.Format(_value));
    }

    // 가격은 올려 쓴다. 가진 골드(버림)가 가격과 같아 보이는데 못 사는 일이 없게.
    [TestCase(270, "270")]
    [TestCase(15000, "15K")]
    [TestCase(48600, "48.6K")]
    [TestCase(87480, "87.5K")]
    [TestCase(1069200, "1.07M")]
    [TestCase(999999, "1M")]
    public void FormatCost_RoundsUp(long _value, string _expected)
    {
        Assert.AreEqual(_expected, ShortNumber.FormatCost(_value));
    }
}
