using NUnit.Framework;

// 숲을 10%씩 벨 때마다 알림: 처음 받은 값·고비를 두 개 이상 건너뛴 값은 기준으로만 쓰고, 다음 고비를 넘을 때 한 번 알린다.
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

    // 접속·불러오기 때 0이 먼저 오고 진짜 값이 뒤따라올 수 있다. 실제 플레이에선 고비 두 개를 한 번에 넘지 않으니(10% = 10만 그루) 그건 기준만 다시 잡는다.
    [Test]
    public void JumpTwoOrMoreSteps_RebaselinesWithoutNotice()
    {
        ForestMilestones _milestones = new(10);
        _milestones.Observe(0, TOTAL);

        Assert.IsNull(_milestones.Observe(450, TOTAL));
        Assert.AreEqual(50, _milestones.Observe(500, TOTAL));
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
