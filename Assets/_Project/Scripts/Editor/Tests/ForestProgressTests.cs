using NUnit.Framework;

// 강화창 위쪽 "벤 나무 %": 내림으로 보여서 다 베기 전에는 100%가 뜨지 않는다.
public class ForestProgressTests
{
    [Test]
    public void Percent_RoundsDown()
    {
        Assert.AreEqual(34, ForestProgress.Percent(340_000, 1_000_000));
        Assert.AreEqual(99, ForestProgress.Percent(999_999, 1_000_000));
    }

    [Test]
    public void Percent_AllFelled_Is100()
    {
        Assert.AreEqual(100, ForestProgress.Percent(1_000_000, 1_000_000));
    }

    [Test]
    public void Percent_NoTrees_IsZero()
    {
        Assert.AreEqual(0, ForestProgress.Percent(0, 0));
    }
}
