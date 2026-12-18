using NUnit.Framework;

// 퀘스트 칸을 보여도 되는 때: 내 플레이어가 있고, 로딩이 끝났고, 엔딩 연출·크레딧(Planting·Ended) 중이 아닐 때만.
public class QuestPresenterTests
{
    [Test]
    public void Visible_WhilePlayingAndClearedForest()
    {
        Assert.IsTrue(QuestPresenter.IsVisible(true, false, CoopRunState.Playing));
        Assert.IsTrue(QuestPresenter.IsVisible(true, false, CoopRunState.Cleared));
    }

    [Test]
    public void Hidden_WithoutLocalPlayer() => Assert.IsFalse(QuestPresenter.IsVisible(false, false, CoopRunState.Playing));

    [Test]
    public void Hidden_WhileLoading() => Assert.IsFalse(QuestPresenter.IsVisible(true, true, CoopRunState.Playing));

    [Test]
    public void Hidden_DuringEndingCinematicAndCredits()
    {
        Assert.IsFalse(QuestPresenter.IsVisible(true, false, CoopRunState.Planting));
        Assert.IsFalse(QuestPresenter.IsVisible(true, false, CoopRunState.Ended));
    }
}
