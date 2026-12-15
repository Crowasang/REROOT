using NUnit.Framework;

// 일꾼 휘두르기 간격, 판 상태별 일꾼 수, 일할 수 있는지.
public class CrewMathTests
{
    [Test]
    public void SwingInterval_IsInverseOfSpeedTimesEfficiency()
    {
        Assert.AreEqual(1f / (2f * 0.5f), CrewMath.SwingInterval(2f, 0.5f), 0.0001f);
    }

    [Test]
    public void SwingInterval_ZeroEfficiency_IsClampedNotInfinite()
    {
        // 공격 속도 × 효율이 0.01보다 작으면 0.01로 본다.
        Assert.AreEqual(1f / 0.01f, CrewMath.SwingInterval(1f, 0f), 0.0001f);
    }

    [Test]
    public void ActiveCount_Playing_IsStatRoundedDownAndCapped()
    {
        Assert.AreEqual(3, CrewMath.ActiveCount(CoopRunState.Playing, 3.4f, 5));
        Assert.AreEqual(5, CrewMath.ActiveCount(CoopRunState.Playing, 9f, 5));
    }

    [Test]
    public void ActiveCount_Cleared_KeepsCrew()
    {
        Assert.AreEqual(2, CrewMath.ActiveCount(CoopRunState.Cleared, 2f, 5));
    }

    [Test]
    public void ActiveCount_PlantingEndedRerooting_IsZero()
    {
        foreach (CoopRunState _state in new[] { CoopRunState.Planting, CoopRunState.Ended, CoopRunState.Rerooting })
        {
            Assert.AreEqual(0, CrewMath.ActiveCount(_state, 5f, 5));
        }
    }

    [Test]
    public void CanWork_OnlyWhilePlaying()
    {
        Assert.IsTrue(CrewMath.CanWork(CoopRunState.Playing));
        Assert.IsFalse(CrewMath.CanWork(CoopRunState.Cleared));
    }
}
