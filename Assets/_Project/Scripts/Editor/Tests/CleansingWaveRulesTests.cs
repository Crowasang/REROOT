using NUnit.Framework;

public class CleansingWaveRulesTests
{
    [TestCase(0f, false)]
    [TestCase(1f, true)]
    public void IsUnlocked_FromOne(float _value, bool _expected) => Assert.AreEqual(_expected, CleansingWaveRules.IsUnlocked(_value));

    [TestCase(true, true, CoopRunState.Playing, false, true)]
    [TestCase(true, true, CoopRunState.Cleared, false, true)]
    [TestCase(false, true, CoopRunState.Cleared, false, false)]
    [TestCase(true, false, CoopRunState.Playing, false, false)]
    [TestCase(true, true, CoopRunState.Planting, false, false)]
    [TestCase(true, true, CoopRunState.Ended, false, false)]
    [TestCase(true, true, CoopRunState.Playing, true, false)]
    public void CanCast(bool _unlocked, bool _ready, CoopRunState _state, bool _inPlainZone, bool _expected)
    {
        Assert.AreEqual(_expected, CleansingWaveRules.CanCast(_unlocked, _ready, _state, _inPlainZone));
    }
}
