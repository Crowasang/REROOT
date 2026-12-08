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
}
