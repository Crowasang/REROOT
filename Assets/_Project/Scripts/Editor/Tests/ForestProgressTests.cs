using NUnit.Framework;

// 강화창 위쪽 "벤 나무 %": 소수점 4자리(100만 그루면 한 그루 = 0.0001%), 내림이라 다 베기 전에는 100%가 뜨지 않는다.
public class ForestProgressTests
{
    [Test]
    public void PercentText_ShowsFourDecimals()
    {
        Assert.AreEqual("34.0000", ForestProgress.PercentText(340_000, 1_000_000));
        Assert.AreEqual("0.0001", ForestProgress.PercentText(1, 1_000_000));
    }

    [Test]
    public void PercentText_RoundsDown()
    {
        Assert.AreEqual("99.9999", ForestProgress.PercentText(999_999, 1_000_000));
        Assert.AreEqual("0.0000", ForestProgress.PercentText(1, 2_000_000));
    }

    [Test]
    public void PercentText_AllFelled_Is100()
    {
        Assert.AreEqual("100.0000", ForestProgress.PercentText(1_000_000, 1_000_000));
    }

    [Test]
    public void PercentText_NoTrees_IsZero()
    {
        Assert.AreEqual("0.0000", ForestProgress.PercentText(0, 0));
    }

    // 숲 지도의 %도 내림이다: 나무가 남아 있으면 100.0이 뜨지 않는다.
    [Test]
    public void FlooredPercent_NeverShows100Early()
    {
        Assert.AreEqual(99.9f, ForestProgress.FlooredPercent(999_999, 1_000_000), 1e-4f);
        Assert.AreEqual(100f, ForestProgress.FlooredPercent(1_000_000, 1_000_000), 1e-4f);
        Assert.AreEqual(12.3f, ForestProgress.FlooredPercent(123_999, 1_000_000), 1e-4f);
    }
}
