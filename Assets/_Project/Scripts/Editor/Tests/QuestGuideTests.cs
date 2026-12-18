using System.Collections.Generic;
using NUnit.Framework;

// 퀘스트 칸 고르기: 움직이기(개인) → 베기(개인, 팀이 베기 단계면 건너뜀) → 팀 튜토리얼 단계.
public class QuestGuideTests
{
    private static readonly List<TutorialStep> STEPS = new()
    {
        new(TutorialGoal.FellTrees, 3, 30, "fell"),
        new(TutorialGoal.FeedWood, 20, 50, "feed"),
        new(TutorialGoal.BuyUpgrade, 1, 100, "buy"),
    };

    [Test]
    public void NotMoved_ShowsMoveFirst()
    {
        Quest _quest = QuestGuide.Pick(false, false, STEPS, 0, 0).Value;

        Assert.AreEqual(QuestKey.Move, _quest.Key);
        Assert.IsFalse(_quest.HasCount);
    }

    [Test]
    public void FellStep_ShowsTeamCountWithMouse()
    {
        Quest _quest = QuestGuide.Pick(true, false, STEPS, 0, 2).Value;

        Assert.AreEqual(QuestKey.MouseLeft, _quest.Key);
        Assert.AreEqual("fell", _quest.Text);
        Assert.AreEqual(2, _quest.Progress);
        Assert.AreEqual(3, _quest.Target);
        Assert.IsTrue(_quest.HasCount);
    }

    [Test]
    public void LateJoiner_SeesChopKeyBeforeTeamStep()
    {
        Quest _before = QuestGuide.Pick(true, false, STEPS, 1, 5).Value;
        Quest _after = QuestGuide.Pick(true, true, STEPS, 1, 5).Value;

        Assert.AreEqual(QuestKey.MouseLeft, _before.Key);
        Assert.IsFalse(_before.HasCount);
        Assert.AreEqual(QuestKey.Interact, _after.Key);
        Assert.AreEqual(5, _after.Progress);
    }

    [Test]
    public void BuyStep_HasNoCount()
    {
        Quest _quest = QuestGuide.Pick(true, true, STEPS, 2, 0).Value;

        Assert.AreEqual(QuestKey.Upgrades, _quest.Key);
        Assert.IsFalse(_quest.HasCount);
    }

    [Test]
    public void AllDone_ShowsNothing() => Assert.IsNull(QuestGuide.Pick(true, true, STEPS, 3, 0));
}
