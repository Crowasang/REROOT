using NUnit.Framework;

// E를 누르면 넣기 시작, 가방이 비거나 범위를 나가면 멈춘다(다시 눌러도 멈추지 않는다).
public class FeedRequestTests
{
    [Test]
    public void Press_ContinuesWhileWoodLeft()
    {
        var _request = new FeedRequest();
        _request.Press();

        Assert.IsTrue(_request.Continue(5));
        Assert.IsTrue(_request.Continue(1));
    }

    [Test]
    public void Continue_BackpackEmpty_StopsUntilPressedAgain()
    {
        var _request = new FeedRequest();
        _request.Press();

        Assert.IsFalse(_request.Continue(0));
        Assert.IsFalse(_request.Continue(5));
        Assert.IsFalse(_request.IsOn);
    }

    [Test]
    public void Press_Twice_KeepsFeeding()
    {
        var _request = new FeedRequest();
        _request.Press();
        _request.Press();

        Assert.IsTrue(_request.Continue(5));
    }

    [Test]
    public void Cancel_Stops()
    {
        var _request = new FeedRequest();
        _request.Press();
        _request.Cancel();

        Assert.IsFalse(_request.Continue(5));
    }

    [Test]
    public void NotPressed_NeverFeeds()
    {
        Assert.IsFalse(new FeedRequest().Continue(5));
    }

    // 용량을 넘겨 담아도(길을 여는 도끼) 비울수록 느려지지 않게, 넣기 시작한 양을 기억한다.
    [Test]
    public void Load_WhileEmptying_KeepsStartAmount()
    {
        var _request = new FeedRequest();
        _request.Press();
        _request.Continue(5000);
        _request.Continue(1200);

        Assert.AreEqual(5000, _request.Load);
    }

    [Test]
    public void Load_MoreWoodWhileFeeding_Grows()
    {
        var _request = new FeedRequest();
        _request.Press();
        _request.Continue(300);
        _request.Continue(900);

        Assert.AreEqual(900, _request.Load);
    }

    [Test]
    public void Load_PressAgainWhileFeeding_KeepsStartAmount()
    {
        var _request = new FeedRequest();
        _request.Press();
        _request.Continue(5000);
        _request.Press();
        _request.Continue(1200);

        Assert.AreEqual(5000, _request.Load);
    }

    [Test]
    public void Load_NextFeed_StartsOver()
    {
        var _request = new FeedRequest();
        _request.Press();
        _request.Continue(5000);
        _request.Continue(0);
        Assert.AreEqual(0, _request.Load);

        _request.Press();
        _request.Continue(100);
        Assert.AreEqual(100, _request.Load);

        _request.Cancel();
        Assert.AreEqual(0, _request.Load);
    }

    [Test]
    public void OverfilledBackpack_EmptiesInEmptySeconds()
    {
        const float DELTA = 1f / 30f;
        var _request = new FeedRequest();
        var _feeder = new Grinder(0f);
        int _count = 6500;
        float _seconds = 0f;
        _request.Press();
        while (_request.Continue(_count) && _seconds < 60f)
        {
            _feeder.SetWoodPerSecond(FeedRate.PerSecond(650, _request.Load, 4f, 1f, 10f));
            _count -= _feeder.Tick(DELTA, _count);
            _seconds += DELTA;
        }

        Assert.AreEqual(4f, _seconds, 0.1f);
    }
}
