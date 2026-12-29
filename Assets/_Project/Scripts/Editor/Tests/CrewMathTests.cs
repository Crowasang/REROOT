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
    public void WorkSpeed_UpgradeSpeedsSwings_DamagePerSwingStays()
    {
        // 기본 효율 0.5, 일꾼 도끼로 0.6(+20%): 휘두르기 비율 0.8 × 1.2, 한 번의 피해는 0.5 / 0.8 그대로.
        Assert.AreEqual(0.96f, CrewMath.SwingRatio(0.8f, 0.6f, 0.5f), 0.0001f);
        Assert.AreEqual(0.625f, CrewMath.DamageShare(0.5f, 0.8f), 0.0001f);
        // 초당 피해 = 공격 속도 × 비율 × 몫 = 효율.
        Assert.AreEqual(0.6f, CrewMath.SwingRatio(0.8f, 0.6f, 0.5f) * CrewMath.DamageShare(0.5f, 0.8f), 0.0001f);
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

    [Test]
    public void DamageShare_IsEfficiencyOverSwingRatio()
    {
        // 휘두르기를 공격 속도의 0.5배로 하면 한 번에 효율/0.5만큼 친다(초당 피해는 그대로).
        Assert.AreEqual(0.1f, CrewMath.DamageShare(0.05f, 0.5f), 0.0001f);
    }

    [Test]
    public void TakeDamage_AccumulatesFractionUntilWhole()
    {
        float _carry = 0f;
        int _total = 0;
        for (int i = 0; i < 9; i++)
        {
            _total += CrewMath.TakeDamage(1, 0.1f, ref _carry);
        }

        Assert.AreEqual(0, _total);
        Assert.AreEqual(1, CrewMath.TakeDamage(1, 0.1f, ref _carry));
    }

    [Test]
    public void TakeDamage_BigDamage_KeepsRemainder()
    {
        float _carry = 0f;
        // 25 × 0.1 = 2.5 → 2, 남은 0.5 + 2.5 = 3.
        Assert.AreEqual(2, CrewMath.TakeDamage(25, 0.1f, ref _carry));
        Assert.AreEqual(3, CrewMath.TakeDamage(25, 0.1f, ref _carry));
    }

    [Test]
    public void GroundLift_FootSunk_RaisesByTheGap()
    {
        // 발바닥 기준 높이 0.03인데 발 뼈가 땅에서 -0.05 → 0.08만큼 더 올린다.
        Assert.AreEqual(0.09f, CrewMath.GroundLift(0.01f, -0.05f, 0.03f), 1e-5f);
    }

    [Test]
    public void GroundLift_FootFloating_Lowers()
    {
        Assert.AreEqual(0.0f, CrewMath.GroundLift(0.1f, 0.13f, 0.03f), 1e-5f);
    }
}
