using NUnit.Framework;

// 나무가 맞았을 때 빨간 번쩍임 세기가 시간에 따라 줄어드는지 확인한다.
public class TreeHitFlashTests
{
    [Test]
    public void Amount_AtStart_IsFullStrength()
    {
        Assert.AreEqual(0.8f, TreeHitFlash.Amount(0f, 0.25f, 0.8f), 0.0001f);
    }

    [Test]
    public void Amount_AtHalf_FadesQuickly()
    {
        // 처음에 빨리 빠지고 끝에서 천천히 사라진다: 세기 × (1 - t)².
        Assert.AreEqual(0.2f, TreeHitFlash.Amount(0.125f, 0.25f, 0.8f), 0.0001f);
    }

    [Test]
    public void Amount_AtOrAfterEnd_IsZero()
    {
        Assert.AreEqual(0f, TreeHitFlash.Amount(0.25f, 0.25f, 0.8f), 0.0001f);
        Assert.AreEqual(0f, TreeHitFlash.Amount(1f, 0.25f, 0.8f), 0.0001f);
    }

    [Test]
    public void Amount_ZeroDuration_IsZero()
    {
        Assert.AreEqual(0f, TreeHitFlash.Amount(0f, 0f, 0.8f), 0.0001f);
    }

    [Test]
    public void Amount_StrengthIsClampedToOne()
    {
        Assert.AreEqual(1f, TreeHitFlash.Amount(0f, 0.25f, 3f), 0.0001f);
    }
}
