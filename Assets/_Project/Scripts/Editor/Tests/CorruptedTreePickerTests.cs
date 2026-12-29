using NUnit.Framework;

// 멀수록 더 오염된 나무: 시작 거리마다 한 단계씩 오르고, 경계에서는 나무마다 달라 섞인다.
public class CorruptedTreePickerTests
{
    private static readonly float[] STARTS = { 120f, 300f, 550f };

    [TestCase(0f, 0)]
    [TestCase(119f, 0)]
    [TestCase(120f, 1)]
    [TestCase(299f, 1)]
    [TestCase(300f, 2)]
    [TestCase(2000f, 3)]
    public void Pick_RisesWithDistance(float _distance, int _expected)
    {
        Assert.AreEqual(_expected, CorruptedTreePicker.Pick(_distance, STARTS, 0f, 0.5f));
    }

    [Test]
    public void Pick_NearBorder_MixesByRoll()
    {
        Assert.AreEqual(0, CorruptedTreePicker.Pick(120f, STARTS, 20f, 0f));
        Assert.AreEqual(1, CorruptedTreePicker.Pick(110f, STARTS, 20f, 0.9f));
    }

    [Test]
    public void Pick_OutsideBlend_IgnoresRoll()
    {
        Assert.AreEqual(1, CorruptedTreePicker.Pick(200f, STARTS, 20f, 0f));
        Assert.AreEqual(1, CorruptedTreePicker.Pick(200f, STARTS, 20f, 0.99f));
    }

    [Test]
    public void Pick_NoStages_NeverCorrupted()
    {
        Assert.AreEqual(0, CorruptedTreePicker.Pick(900f, new float[0], 20f, 0.5f));
    }
}
