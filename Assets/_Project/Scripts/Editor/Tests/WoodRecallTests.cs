using NUnit.Framework;

// 목재 회수: 가져갈 양(가방 × 비율, 올림)과 회수 시각(간격마다 한 번, 꺼져 있으면 안 함)
public class WoodRecallTests
{
    [Test]
    public void TakeAmount_Ratio()
    {
        Assert.AreEqual(3, WoodRecall.TakeAmount(10, 0.3f));
        Assert.AreEqual(3, WoodRecall.TakeAmount(7, 0.3f));
        Assert.AreEqual(10, WoodRecall.TakeAmount(10, 1f));
        Assert.AreEqual(10, WoodRecall.TakeAmount(10, 1.5f));
        Assert.AreEqual(0, WoodRecall.TakeAmount(0, 0.5f));
        Assert.AreEqual(0, WoodRecall.TakeAmount(10, 0f));
        Assert.AreEqual(1, WoodRecall.TakeAmount(1, 0.3f));
    }

    [Test]
    public void Timer_Disabled_NeverDue()
    {
        var _timer = new WoodRecall.Timer();

        Assert.IsFalse(_timer.Tick(0, 30f, false));
        Assert.IsFalse(_timer.Tick(100, 30f, false));
    }

    [Test]
    public void Timer_Enabled_DueOncePerInterval()
    {
        var _timer = new WoodRecall.Timer();

        Assert.IsFalse(_timer.Tick(0, 30f, true));
        Assert.IsFalse(_timer.Tick(29.9, 30f, true));
        Assert.IsTrue(_timer.Tick(30, 30f, true));
        Assert.IsFalse(_timer.Tick(31, 30f, true));
        Assert.IsTrue(_timer.Tick(60, 30f, true));
    }

    // 간격 강화를 사면 남은 시간이 새 간격보다 길지 않게 줄어든다.
    [Test]
    public void Timer_IntervalShortened_DueSooner()
    {
        var _timer = new WoodRecall.Timer();
        _timer.Tick(0, 30f, true);

        Assert.IsFalse(_timer.Tick(5, 10f, true));
        Assert.IsTrue(_timer.Tick(15, 10f, true));
    }

    // 꺼졌다 켜지면(REROOT 뒤 다시 해금) 처음부터 한 간격을 기다린다.
    [Test]
    public void Timer_DisabledThenEnabled_Restarts()
    {
        var _timer = new WoodRecall.Timer();
        _timer.Tick(0, 30f, true);
        _timer.Tick(20, 30f, false);

        Assert.IsFalse(_timer.Tick(40, 30f, true));
        Assert.IsTrue(_timer.Tick(70, 30f, true));
    }
}
