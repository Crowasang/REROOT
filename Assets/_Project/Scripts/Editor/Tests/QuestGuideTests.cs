using System.Collections.Generic;
using NUnit.Framework;

// 퀘스트 칸 고르기: 움직이기(개인) → 베기(개인, 팀이 베기 단계면 건너뜀) → 팀 튜토리얼 단계 → 씨앗 강화 → 숲 지도(개인).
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
    public void SeedUpgrade_ShownOnlyAfterTeamSteps()
    {
        Quest _during = QuestGuide.Pick(true, true, STEPS, 2, 0, true).Value;
        Quest _after = QuestGuide.Pick(true, true, STEPS, 3, 0, true).Value;

        Assert.AreEqual("buy", _during.Text);
        Assert.AreEqual(QuestGuide.SEED_TEXT, _after.Text);
        Assert.AreEqual(QuestKey.Upgrades, _after.Key);
    }

    // 지도 키는 다른 안내가 다 끝난 뒤에, 지도를 한 번 열 때까지 보인다.
    [Test]
    public void ForestMap_ShownLast_UntilOpened()
    {
        Quest _duringSteps = QuestGuide.Pick(true, true, STEPS, 2, 0, false, true).Value;
        Quest _withSeeds = QuestGuide.Pick(true, true, STEPS, 3, 0, true, true).Value;
        Quest _after = QuestGuide.Pick(true, true, STEPS, 3, 0, false, true).Value;

        Assert.AreEqual("buy", _duringSteps.Text);
        Assert.AreEqual(QuestGuide.SEED_TEXT, _withSeeds.Text);
        Assert.AreEqual(QuestKey.Map, _after.Key);
        Assert.AreEqual(QuestGuide.MAP_TEXT, _after.Text);
        Assert.IsFalse(_after.HasCount);
    }

    // 처음 뜬 판에서는 열어 볼 때까지 보이고, 지난 판에서 이미 봤으면 다시 뜨지 않는다.
    [TestCase(false, false, true)]
    [TestCase(true, false, false)]
    [TestCase(false, true, false)]
    public void NeedsMap_OnlyFirstTime(bool _hasOpenedMap, bool _hasSeenBefore, bool _expected)
        => Assert.AreEqual(_expected, QuestGuide.NeedsMap(_hasOpenedMap, _hasSeenBefore));

    [Test]
    public void AllDone_ShowsNothing() => Assert.IsNull(QuestGuide.Pick(true, true, STEPS, 3, 0));

    // 씨앗이 생기면 뜨고, 씨앗 강화를 하나 사면 씨앗이 남아도 다시 뜨지 않는다.
    [Test]
    public void NeedsSeedUpgrade_FromFirstSeeds_UntilFirstSeedUpgrade()
    {
        UpgradeData _wood = UpgradeTestUtil.CreateUpgrade("wood");
        UpgradeData _seed = UpgradeTestUtil.CreateUpgrade("seed", 10, 1);
        UpgradeTestUtil.SetCurrency(_seed, UpgradeCurrency.Seed);
        using Wallet _wallet = new();
        UpgradeService _service = new(UpgradeTestUtil.CreateCatalog(null, _wood, _seed), _wallet);
        UpgradeData[] _all = { _wood, _seed };
        UpgradeTestUtil.SetLevel(_service, _wood, 1);

        Assert.IsFalse(QuestGuide.NeedsSeedUpgrade(0, _all, _service));
        Assert.IsTrue(QuestGuide.NeedsSeedUpgrade(2, _all, _service));

        UpgradeTestUtil.SetLevel(_service, _seed, 1);
        Assert.IsFalse(QuestGuide.NeedsSeedUpgrade(2, _all, _service));
    }
}
