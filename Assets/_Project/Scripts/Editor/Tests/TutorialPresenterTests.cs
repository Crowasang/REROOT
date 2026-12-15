using NUnit.Framework;

// 튜토리얼 칸을 보일지: 내 플레이어가 있고, 단계가 남았고, 엔딩 연출·크레딧(Planting·Ended) 중이 아닐 때만.
public class TutorialPresenterTests
{
    [Test]
    public void Visible_WhilePlayingWithStepsLeft() => Assert.IsTrue(TutorialPresenter.IsVisible(true, 1, 3, CoopRunState.Playing));

    [Test]
    public void Hidden_WithoutLocalPlayer() => Assert.IsFalse(TutorialPresenter.IsVisible(false, 1, 3, CoopRunState.Playing));

    [Test]
    public void Hidden_WhenAllStepsDone() => Assert.IsFalse(TutorialPresenter.IsVisible(true, 3, 3, CoopRunState.Playing));

    [Test]
    public void Hidden_DuringEndingCinematicAndCredits()
    {
        Assert.IsFalse(TutorialPresenter.IsVisible(true, 0, 3, CoopRunState.Planting));
        Assert.IsFalse(TutorialPresenter.IsVisible(true, 0, 3, CoopRunState.Ended));
    }

    [Test]
    public void Visible_OnRerootScreenAndClearedForest()
    {
        Assert.IsTrue(TutorialPresenter.IsVisible(true, 0, 3, CoopRunState.Rerooting));
        Assert.IsTrue(TutorialPresenter.IsVisible(true, 0, 3, CoopRunState.Cleared));
    }
}
