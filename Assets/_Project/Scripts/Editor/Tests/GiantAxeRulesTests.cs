using NUnit.Framework;

// 길을 여는 도끼를 쓸 수 있는 때와, 내리찍는 동작의 시간표.
public class GiantAxeRulesTests
{
    [TestCase(true, true, CoopRunState.Playing, false, false, true)]
    [TestCase(false, true, CoopRunState.Playing, false, false, false)]
    [TestCase(true, false, CoopRunState.Playing, false, false, false)]
    [TestCase(true, true, CoopRunState.Planting, false, false, false)]
    [TestCase(true, true, CoopRunState.Playing, true, false, false)]
    [TestCase(true, true, CoopRunState.Playing, false, true, false)]
    public void CanCast(bool _unlocked, bool _ready, CoopRunState _state, bool _inPlainZone, bool _bagFull, bool _expected)
    {
        Assert.AreEqual(_expected, GiantAxeRules.CanCast(_unlocked, _ready, _state, _inPlainZone, _bagFull));
    }

    [Test]
    public void AxeLength_GrowsWithLane_WithinLimits()
    {
        Assert.AreEqual(10f, GiantAxeRules.AxeLength(20f, 0.4f, 10f, 24f), 0.001f);
        Assert.AreEqual(16f, GiantAxeRules.AxeLength(40f, 0.4f, 10f, 24f), 0.001f);
        Assert.AreEqual(24f, GiantAxeRules.AxeLength(120f, 0.4f, 10f, 24f), 0.001f);
    }

    [Test]
    public void Pitch_RisesThenSlamsToGround()
    {
        const float RAISE = 0.4f, SLAM = 0.2f, TOP = 60f, BACK = 15f;

        Assert.AreEqual(TOP, GiantAxeRules.Pitch(0f, RAISE, SLAM, TOP, BACK), 0.001f);
        Assert.AreEqual(TOP + BACK, GiantAxeRules.Pitch(RAISE, RAISE, SLAM, TOP, BACK), 0.001f);
        Assert.AreEqual(0f, GiantAxeRules.Pitch(RAISE + SLAM, RAISE, SLAM, TOP, BACK), 0.001f);
        Assert.AreEqual(0f, GiantAxeRules.Pitch(5f, RAISE, SLAM, TOP, BACK), 0.001f);
        // 내리찍기는 점점 빨라진다: 절반 시간에는 아직 절반 넘게 남아 있다.
        Assert.Greater(GiantAxeRules.Pitch(RAISE + SLAM * 0.5f, RAISE, SLAM, TOP, BACK), (TOP + BACK) * 0.5f);
    }

    [Test]
    public void Shake_FadesWithDistance()
    {
        Assert.AreEqual(2f, GiantAxeRules.Shake(2f, 0f, 40f), 0.001f);
        Assert.AreEqual(1f, GiantAxeRules.Shake(2f, 20f, 40f), 0.001f);
        Assert.AreEqual(0f, GiantAxeRules.Shake(2f, 50f, 40f), 0.001f);
    }
}
