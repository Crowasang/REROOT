using NUnit.Framework;

// 튀는 나무의 자세한 정도: 가까이 몇 그루만 튀면 원래 모습, 멀거나 한꺼번에 많이 튀면 단순하게.
public class TreePopDetailTests
{
    private static readonly float[] DISTANCES = { 10f, 20f, 40f };

    [TestCase(0f, 0)]
    [TestCase(9f, 0)]
    [TestCase(15f, 1)]
    [TestCase(39f, 2)]
    [TestCase(200f, 3)]
    public void Band_GrowsWithDistance(float _distance, int _expected)
    {
        Assert.AreEqual(_expected, TreePopDetail.Band(_distance * _distance, DISTANCES));
    }

    [Test]
    public void FewNearTrees_KeepFullDetail()
    {
        Assert.AreEqual(0, TreePopDetail.Lod(0, 10, 60, 8));
    }

    [TestCase(60, 1)]
    [TestCase(239, 1)]
    [TestCase(240, 2)]
    [TestCase(600, 2)]
    public void ManyTreesAtOnce_GetSimpler(int _count, int _expected)
    {
        Assert.AreEqual(_expected, TreePopDetail.Lod(0, _count, 60, 8));
    }

    [Test]
    public void FarBand_IsSimpler_ButNeverPastLastLod()
    {
        Assert.AreEqual(3, TreePopDetail.Lod(3, 10, 60, 8));
        Assert.AreEqual(2, TreePopDetail.Lod(3, 600, 60, 3));
        Assert.AreEqual(0, TreePopDetail.Lod(3, 600, 60, 1));
    }
}
