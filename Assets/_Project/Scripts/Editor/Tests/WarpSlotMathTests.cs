using NUnit.Framework;

// 순간이동 칸 덮개: 쿨타임 중 남은 비율(1 = 다 어두움, 0 = 다 밝음).
public class WarpSlotMathTests
{
    [Test]
    public void Shade_Start_IsOne()
    {
        Assert.AreEqual(1f, WarpSlotMath.Shade(0d, 10d, 10d), 0.0001f);
    }

    [Test]
    public void Shade_Half()
    {
        Assert.AreEqual(0.5f, WarpSlotMath.Shade(5d, 10d, 10d), 0.0001f);
    }

    [Test]
    public void Shade_Ready_IsZero()
    {
        Assert.AreEqual(0f, WarpSlotMath.Shade(12d, 10d, 10d), 0.0001f);
    }

    [Test]
    public void Shade_ZeroDuration_IsZero()
    {
        Assert.AreEqual(0f, WarpSlotMath.Shade(0d, 10d, 0d), 0.0001f);
    }

    [Test]
    public void Shade_ClockBehind_ClampsToOne()
    {
        Assert.AreEqual(1f, WarpSlotMath.Shade(-5d, 10d, 10d), 0.0001f);
    }
}
