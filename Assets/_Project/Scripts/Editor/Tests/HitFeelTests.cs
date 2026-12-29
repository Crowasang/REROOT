using NUnit.Framework;

// 손맛 계산: 공격이 빠르면 멈칫이 짧다.
public class HitFeelTests
{
    [Test]
    public void Stop_IsShorterWhenAttackingFast()
    {
        Assert.AreEqual(0.05f, HitFeel.StopSeconds(0.05f, 0.1f, 1f), 1e-5f);
        Assert.AreEqual(0.01f, HitFeel.StopSeconds(0.05f, 0.1f, 10f), 1e-5f);
    }
}
