using NUnit.Framework;

// 엔딩에 보일 걸린 시간: 크레딧이 시작될 때 한 번 멈추고, 판이 끝날 때 다시 재지 않는다(크레딧 길이를 더하지 않음).
public class EndingClockTests
{
    [Test]
    public void EndingSeconds_KeepsFirstFreeze()
    {
        Assert.AreEqual(100d, EndingClock.Freeze(100d, 140d));
    }

    [Test]
    public void EndingSeconds_FreezesNowWhenEmpty()
    {
        Assert.AreEqual(140d, EndingClock.Freeze(0d, 140d));
    }
}
