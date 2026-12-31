using NUnit.Framework;

// 메인 화면 이어하기 버튼에 적는 저장 요약: 실제로 이어질 숲과 같은 숫자여야 한다.
public class TitleSaveSummaryTests
{
    private const int GOAL = 1_000_000;
    private const int LAYOUT = 3;

    private static CoopWorldData World(int _felled) => new()
    {
        TreesFelled = _felled,
        PlaySeconds = 4320,
        Money = 1_250_000,
        Seeds = 12,
        Forest = new ForestSaveData { LayoutVersion = LAYOUT, FelledBits = "x" },
    };

    [Test]
    public void From_NoProgress_IsNull()
    {
        Assert.IsNull(TitleSaveSummary.From(new CoopWorldData(), GOAL, LAYOUT));
    }

    [Test]
    public void From_CopiesNumbersAndRatio()
    {
        TitleSaveSummary _save = TitleSaveSummary.From(World(250_000), GOAL, LAYOUT);

        Assert.AreEqual(250_000, _save.Felled);
        Assert.AreEqual(GOAL, _save.Goal);
        Assert.AreEqual(0.25f, _save.Ratio, 1e-5f);
        Assert.AreEqual(4320, _save.PlaySeconds);
        Assert.AreEqual(1_250_000, _save.Money);
        Assert.AreEqual(12, _save.Seeds);
    }

    [Test]
    public void From_OtherForestLayout_ShowsFreshForest()
    {
        TitleSaveSummary _save = TitleSaveSummary.From(World(250_000), GOAL, LAYOUT + 1);

        Assert.AreEqual(0, _save.Felled);
        Assert.AreEqual(1_250_000, _save.Money);
    }

    [Test]
    public void Ratio_NeverPassesOne()
    {
        Assert.AreEqual(1f, TitleSaveSummary.From(World(GOAL + 5), GOAL, LAYOUT).Ratio);
    }
}
