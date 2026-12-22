using NUnit.Framework;

// 협동 HUD를 보이는 때: 내 플레이어가 있고, 씨앗 심기 연출·크레딧 중이 아닐 때만.
public class CoopHudPresenterTests
{
    [TestCase(CoopRunState.Playing)]
    [TestCase(CoopRunState.Cleared)]
    [TestCase(CoopRunState.Ended)]
    public void IsVisible_HasPlayer_ShowsOutsideCinematic(CoopRunState _state)
    {
        Assert.That(CoopHudPresenter.IsVisible(true, _state), Is.True);
    }

    [Test]
    public void IsVisible_PlantingAndCredits_Hides()
    {
        Assert.That(CoopHudPresenter.IsVisible(true, CoopRunState.Planting), Is.False);
    }

    [Test]
    public void IsVisible_NoPlayer_Hides()
    {
        Assert.That(CoopHudPresenter.IsVisible(false, CoopRunState.Playing), Is.False);
    }
}
