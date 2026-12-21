using NUnit.Framework;

// 손맛 계산: 쓰러뜨린 수가 많을수록 세게 튕기되 상한이 있고, 공격이 빠르면 멈칫이 짧다.
public class HitFeelTests
{
    [Test]
    public void Kick_GrowsWithFelled_UpToMax()
    {
        Assert.AreEqual(0.4f, HitFeel.KickDegrees(0, 0.4f, 1f, 2f), 1e-5f);
        Assert.AreEqual(1f, HitFeel.KickDegrees(1, 0.4f, 1f, 2f), 1e-5f);
        Assert.AreEqual(1.5f, HitFeel.KickDegrees(2, 0.4f, 1f, 2f), 1e-5f);
        Assert.AreEqual(2f, HitFeel.KickDegrees(100, 0.4f, 1f, 2f), 1e-5f);
    }

    [Test]
    public void Stop_IsShorterWhenAttackingFast()
    {
        Assert.AreEqual(0.05f, HitFeel.StopSeconds(0.05f, 0.1f, 1f), 1e-5f);
        Assert.AreEqual(0.01f, HitFeel.StopSeconds(0.05f, 0.1f, 10f), 1e-5f);
    }
}
