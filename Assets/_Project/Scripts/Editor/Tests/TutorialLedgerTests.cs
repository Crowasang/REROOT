using System.Collections.Generic;
using NUnit.Framework;

// 튜토리얼 규칙: 지금 단계의 목표만 세고, 목표에 닿으면 보상을 주고 다음 단계로, 다 끝나면 더 세지 않는다.
public class TutorialLedgerTests
{
    private static TutorialLedger CreateLedger()
    {
        return new TutorialLedger(new List<TutorialStep>
        {
            new(TutorialGoal.FellTrees, 3, 30, "Chop down trees"),
            new(TutorialGoal.FeedWood, 20, 50, "Feed wood into the grinder (E)"),
            new(TutorialGoal.BuyUpgrade, 1, 100, "Buy an upgrade (Tab)"),
        });
    }

    [Test]
    public void Record_MatchingGoal_AddsProgress()
    {
        TutorialLedger _ledger = CreateLedger();
        Assert.AreEqual(0, _ledger.Record(TutorialGoal.FellTrees, 2));
        Assert.AreEqual(0, _ledger.StepIndex);
        Assert.AreEqual(2, _ledger.Progress);
    }

    [Test]
    public void Record_OtherGoal_Ignored()
    {
        TutorialLedger _ledger = CreateLedger();
        Assert.AreEqual(0, _ledger.Record(TutorialGoal.FeedWood, 50));
        Assert.AreEqual(0, _ledger.Progress);
    }

    [Test]
    public void Record_ReachesTarget_GivesRewardAndNextStep()
    {
        TutorialLedger _ledger = CreateLedger();
        _ledger.Record(TutorialGoal.FellTrees, 2);
        Assert.AreEqual(30, _ledger.Record(TutorialGoal.FellTrees, 5));
        Assert.AreEqual(1, _ledger.StepIndex);
        Assert.AreEqual(0, _ledger.Progress, "넘친 양은 다음 단계로 넘어가지 않는다");
        Assert.AreEqual(TutorialGoal.FeedWood, _ledger.Current.Goal);
    }

    [Test]
    public void Record_AfterLastStep_IsDoneAndIgnored()
    {
        TutorialLedger _ledger = CreateLedger();
        _ledger.Restore(2, 0);
        Assert.AreEqual(100, _ledger.Record(TutorialGoal.BuyUpgrade, 1));
        Assert.IsTrue(_ledger.IsDone);
        Assert.IsNull(_ledger.Current);
        Assert.AreEqual(0, _ledger.Record(TutorialGoal.BuyUpgrade, 1));
        Assert.AreEqual(3, _ledger.StepIndex);
    }

    [Test]
    public void Restore_OutOfRange_IsClamped()
    {
        TutorialLedger _ledger = CreateLedger();
        _ledger.Restore(9, 5);
        Assert.AreEqual(3, _ledger.StepIndex);
        Assert.IsTrue(_ledger.IsDone);
        Assert.AreEqual(0, _ledger.Progress);

        _ledger.Restore(1, -4);
        Assert.AreEqual(1, _ledger.StepIndex);
        Assert.AreEqual(0, _ledger.Progress);
    }

    [Test]
    public void Restore_KeepsProgressBelowTarget()
    {
        TutorialLedger _ledger = CreateLedger();
        _ledger.Restore(1, 12);
        Assert.AreEqual(12, _ledger.Progress);
        Assert.AreEqual(50, _ledger.Record(TutorialGoal.FeedWood, 8));
    }

    [Test]
    public void NoSteps_IsDoneFromStart()
    {
        TutorialLedger _ledger = new TutorialLedger(new List<TutorialStep>());
        Assert.IsTrue(_ledger.IsDone);
        Assert.AreEqual(0, _ledger.Record(TutorialGoal.FellTrees, 1));
    }
}
