using NUnit.Framework;

// 쿨타임(목재 순간이동): 시작한 뒤 정한 초가 지나야 다시 쓸 수 있다.
public class CooldownTests
{
    [Test]
    public void New_IsReady()
    {
        Cooldown _cooldown = new();

        Assert.IsTrue(_cooldown.IsReady(0d));
        Assert.AreEqual(0d, _cooldown.Remaining(0d));
    }

    [Test]
    public void Start_WaitsSeconds()
    {
        Cooldown _cooldown = new();

        _cooldown.Start(10d, 60f);

        Assert.IsFalse(_cooldown.IsReady(69.9d));
        Assert.AreEqual(30d, _cooldown.Remaining(40d), 1e-6);
        Assert.IsTrue(_cooldown.IsReady(70d));
        Assert.AreEqual(0d, _cooldown.Remaining(80d));
    }

    [Test]
    public void Start_NegativeSeconds_ReadyNow()
    {
        Cooldown _cooldown = new();

        _cooldown.Start(0d, -5f);

        Assert.IsTrue(_cooldown.IsReady(0d));
    }
}
