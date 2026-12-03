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

    [Test]
    public void Multiplier_OnePlayer_IsOne() => Assert.AreEqual(1f, PlayerCountScaling.Multiplier(1, 0.5f));
}
