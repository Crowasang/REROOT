using NUnit.Framework;
using UnityEngine;

// 강화 트리를 보이는 칸에 맞추는 축소 비율 계산 확인
public class UpgradeTreeFitTests
{
    private static readonly Vector2 VIEW = new(1840f, 700f);
    private const float MIN_SCALE = 0.7f;

    [Test]
    public void Scale_FitsAlready_IsOne()
    {
        Assert.AreEqual(1f, UpgradeTreeFit.Scale(new Vector2(500f, 300f), VIEW, MIN_SCALE), 0.0001f);
    }

    [Test]
    public void Scale_TooTall_FitsHeight()
    {
        Assert.AreEqual(0.5f, UpgradeTreeFit.Scale(new Vector2(500f, 1400f), VIEW, MIN_SCALE), 0.0001f);
    }

    [Test]
    public void Scale_TooWide_AboveMin_FitsWidth()
    {
        Assert.AreEqual(1840f / 2530f, UpgradeTreeFit.Scale(new Vector2(2530f, 340f), VIEW, MIN_SCALE), 0.0001f);
    }

    [Test]
    public void Scale_TooWide_BelowMin_StopsAtMin()
    {
        Assert.AreEqual(MIN_SCALE, UpgradeTreeFit.Scale(new Vector2(4310f, 600f), VIEW, MIN_SCALE), 0.0001f);
    }

    [Test]
    public void Scale_TooWideAndTall_HeightWinsOverMin()
    {
        Assert.AreEqual(0.5f, UpgradeTreeFit.Scale(new Vector2(4310f, 1400f), VIEW, MIN_SCALE), 0.0001f);
    }

    [Test]
    public void NeedsScroll_OnlyWhenScaledWidthExceedsView()
    {
        Assert.IsTrue(UpgradeTreeFit.NeedsScroll(new Vector2(4310f, 600f), VIEW, MIN_SCALE));
        Assert.IsFalse(UpgradeTreeFit.NeedsScroll(new Vector2(2530f, 340f), VIEW, MIN_SCALE));
    }
}
