using NUnit.Framework;

// 플레이 시간: 세이브에 있던 시간 + 이번에 연 뒤 흐른 시간.
public class PlayClockTests
{
    [Test]
    public void Total_AddsElapsedToSaved()
    {
        PlayClock _clock = new(100.0, 50.0);

        Assert.AreEqual(130.0, _clock.Total(80.0), 1e-9);
    }

    [Test]
    public void Total_TimeBeforeStart_ClampedToSaved()
    {
        PlayClock _clock = new(100.0, 50.0);

        Assert.AreEqual(100.0, _clock.Total(10.0), 1e-9);
    }

    [Test]
    public void Total_NegativeSaved_TreatedAsZero()
    {
        PlayClock _clock = new(-20.0, 0.0);

        Assert.AreEqual(5.0, _clock.Total(5.0), 1e-9);
    }
}
