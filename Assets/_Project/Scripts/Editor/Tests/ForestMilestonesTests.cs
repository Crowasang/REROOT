using NUnit.Framework;

// 숲을 10%씩 벨 때마다 알림: 처음 받은 값은 기준으로만 쓰고, 넘은 가장 높은 고비를 한 번만 알린다.
public class ForestMilestonesTests
{
    private const int TOTAL = 1000;

    [Test]
    public void FirstObserve_NoNotice()
    {
        ForestMilestones _milestones = new(10);

        Assert.IsNull(_milestones.Observe(350, TOTAL));
    }

    [Test]
    public void CrossTen_Returns10()
    {
        ForestMilestones _milestones = new(10);
        _milestones.Observe(50, TOTAL);

        Assert.AreEqual(10, _milestones.Observe(120, TOTAL));
    }

    [Test]
    public void JumpSeveral_ReturnsHighest()
    {
        ForestMilestones _milestones = new(10);
        _milestones.Observe(50, TOTAL);

        Assert.AreEqual(30, _milestones.Observe(370, TOTAL));
    }

    [Test]
    public void SameStep_NoRepeat()
    {
        ForestMilestones _milestones = new(10);
        _milestones.Observe(50, TOTAL);
        _milestones.Observe(120, TOTAL);

        Assert.IsNull(_milestones.Observe(150, TOTAL));
    }

    [Test]
    public void Decrease_ResetsWithoutNotice()
    {
        ForestMilestones _milestones = new(10);
        _milestones.Observe(500, TOTAL);

        Assert.IsNull(_milestones.Observe(0, TOTAL));
        Assert.AreEqual(10, _milestones.Observe(110, TOTAL));
    }

    [Test]
    public void ZeroTotal_NoNotice()
    {
        ForestMilestones _milestones = new(10);
        _milestones.Observe(0, 0);

        Assert.IsNull(_milestones.Observe(10, 0));
    }

    [Test]
    public void FullForest_Returns100Never()
    {
        ForestMilestones _milestones = new(10);
        _milestones.Observe(950, TOTAL);

        Assert.IsNull(_milestones.Observe(1000, TOTAL));
    }
}
