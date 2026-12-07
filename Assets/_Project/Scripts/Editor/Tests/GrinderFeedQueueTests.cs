using NUnit.Framework;

// 분쇄기에 던져 넣어 날아가는 중인 목재: 도착 시각이 되어야 투입구에 들어간다.
public class GrinderFeedQueueTests
{
    [Test]
    public void Pending_SumsEnqueued()
    {
        GrinderFeedQueue _queue = new();
        _queue.Enqueue(2, 1.0);
        _queue.Enqueue(3, 1.5);

        Assert.AreEqual(5, _queue.Pending);
    }

    [Test]
    public void TakeLanded_BeforeLandTime_ReturnsZero()
    {
        GrinderFeedQueue _queue = new();
        _queue.Enqueue(2, 1.0);

        Assert.AreEqual(0, _queue.TakeLanded(0.9));
        Assert.AreEqual(2, _queue.Pending);
    }

    [Test]
    public void TakeLanded_AtLandTime_ReturnsAndRemoves()
    {
        GrinderFeedQueue _queue = new();
        _queue.Enqueue(2, 1.0);

        Assert.AreEqual(2, _queue.TakeLanded(1.0));
        Assert.AreEqual(0, _queue.Pending);
    }

    [Test]
    public void TakeLanded_OnlyTakesLandedOnes()
    {
        GrinderFeedQueue _queue = new();
        _queue.Enqueue(2, 1.0);
        _queue.Enqueue(3, 2.0);

        Assert.AreEqual(2, _queue.TakeLanded(1.5));
        Assert.AreEqual(3, _queue.Pending);
    }

    [Test]
    public void Enqueue_NonPositive_Ignored()
    {
        GrinderFeedQueue _queue = new();
        _queue.Enqueue(0, 1.0);
        _queue.Enqueue(-2, 1.0);

        Assert.AreEqual(0, _queue.Pending);
    }

    [Test]
    public void Clear_DropsEverything()
    {
        GrinderFeedQueue _queue = new();
        _queue.Enqueue(4, 1.0);

        _queue.Clear();

        Assert.AreEqual(0, _queue.Pending);
        Assert.AreEqual(0, _queue.TakeLanded(10.0));
    }
}
