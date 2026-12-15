using NUnit.Framework;

// 판 상태를 어느 쪽으로 볼지(숲을 다 벴는지, 세이브에 "다 벴음"으로 남길지)
public class CoopRunStatesTests
{
    [TestCase(CoopRunState.Playing, false)]
    [TestCase(CoopRunState.Rerooting, false)]
    [TestCase(CoopRunState.Cleared, true)]
    [TestCase(CoopRunState.Planting, true)]
    [TestCase(CoopRunState.Ended, true)]
    public void IsForestCleared(CoopRunState _state, bool _expected)
    {
        Assert.AreEqual(_expected, CoopRunStates.IsForestCleared(_state));
    }

    // 연출 중 호스트가 나가면 다시 세계수를 벤다(엔딩은 연출이 끝나야 저장).
    [TestCase(CoopRunState.Playing, false)]
    [TestCase(CoopRunState.Cleared, true)]
    [TestCase(CoopRunState.Planting, true)]
    [TestCase(CoopRunState.Ended, false)]
    public void SavesAsCleared(CoopRunState _state, bool _expected)
    {
        Assert.AreEqual(_expected, CoopRunStates.SavesAsCleared(_state));
    }

    [Test]
    public void SavesAsEnded_PlantingAfterCredits()
    {
        // 크레딧이 시작되면(엔딩 시간이 멈춤) 그 뒤에 나가도 엔딩을 본 것으로 남는다.
        Assert.IsTrue(CoopRunStates.SavesAsEnded(CoopRunState.Planting, 120d));
    }

    [Test]
    public void SavesAsEnded_PlantingBeforeCredits()
    {
        Assert.IsFalse(CoopRunStates.SavesAsEnded(CoopRunState.Planting, 0d));
    }

    [Test]
    public void SavesAsEnded_Ended()
    {
        Assert.IsTrue(CoopRunStates.SavesAsEnded(CoopRunState.Ended, 0d));
    }

    [Test]
    public void SavesAsEnded_Cleared()
    {
        Assert.IsFalse(CoopRunStates.SavesAsEnded(CoopRunState.Cleared, 0d));
    }
}
