using NUnit.Framework;

// 협동 인원 보정: 나무 체력을 늘리는 대신 받는 피해를 인원 배율로 나눈다(최소 1).
public class PlayerCountScalingTests
{
    [Test]
    public void NoScaling_ByDefault() => Assert.AreEqual(10, PlayerCountScaling.ScaleDamage(10, 4, 0f));

    [Test]
    public void FourPlayers_HalfDamage_WhenPerExtraIsOneThird() => Assert.AreEqual(5, PlayerCountScaling.ScaleDamage(10, 4, 1f / 3f));

    [Test]
    public void Damage_NeverBelowOne() => Assert.AreEqual(1, PlayerCountScaling.ScaleDamage(1, 4, 5f));

    [TestCase(0, 0.3f)]
    [TestCase(1, 0.3f)]
    [TestCase(2, 0.5f)]
    [TestCase(9, 1f)]
    public void Pick_ReadsTableByPlayers(int _players, float _expected)
        => Assert.AreEqual(_expected, PlayerCountScaling.Pick(new[] { 0.3f, 0.5f, 1f }, _players));

    [Test]
    public void Pick_EmptyTable_IsOne() => Assert.AreEqual(1f, PlayerCountScaling.Pick(new float[0], 2));

    // 처음 속도 2는 그대로, 강화로 늘어난 몫에만 0.3배.
    [TestCase(2f, 2f)]
    [TestCase(12f, 5f)]
    [TestCase(1f, 1f)]
    public void ScaleUpgraded_KeepsBaseSpeed(float _total, float _expected)
        => Assert.AreEqual(_expected, PlayerCountScaling.ScaleUpgraded(_total, 2f, 0.3f), 1e-4f);

    [Test]
    public void Multiplier_OnePlayer_IsOne() => Assert.AreEqual(1f, PlayerCountScaling.Multiplier(1, 0.5f));
}
