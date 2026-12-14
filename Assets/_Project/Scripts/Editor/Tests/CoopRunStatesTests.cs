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
}
