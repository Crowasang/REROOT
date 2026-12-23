using NUnit.Framework;

// 그래픽 품질: 높음은 에셋 값 그대로, 낮출수록 가벼워지고, 약한 그래픽 카드는 낮음으로 시작한다.
public class GraphicsQualityPolicyTests
{
    [Test]
    public void High_KeepsAssetValues()
    {
        Assert.AreEqual(1f, GraphicsQualityPolicy.RenderScale(GraphicsQuality.High, 1f, 1080));
        Assert.AreEqual(30f, GraphicsQualityPolicy.ShadowDistance(GraphicsQuality.High, 30f));
        Assert.AreEqual(2, GraphicsQualityPolicy.ShadowCascades(GraphicsQuality.High, 2));
        Assert.AreEqual(4, GraphicsQualityPolicy.Msaa(GraphicsQuality.High, 4));
    }

    [Test]
    public void Lower_IsLighter()
    {
        float _medium = GraphicsQualityPolicy.RenderScale(GraphicsQuality.Medium, 1f, 1080);
        Assert.Less(_medium, 1f);
        Assert.Less(GraphicsQualityPolicy.RenderScale(GraphicsQuality.Low, 1f, 1080), _medium);
        Assert.Less(GraphicsQualityPolicy.ShadowDistance(GraphicsQuality.Medium, 30f), 30f);
        Assert.AreEqual(0f, GraphicsQualityPolicy.ShadowDistance(GraphicsQuality.Low, 30f));
        Assert.AreEqual(1, GraphicsQualityPolicy.Msaa(GraphicsQuality.Medium, 4));
    }

    // GPU 부담은 그리는 점 수를 따라간다. 해상도가 높은 모니터에서도 그리는 줄 수를 품질마다 묶는다.
    [TestCase(GraphicsQuality.High, 1080, 1080)]
    [TestCase(GraphicsQuality.High, 1440, 1440)]
    [TestCase(GraphicsQuality.High, 2160, 1440)]
    [TestCase(GraphicsQuality.Medium, 2160, 1080)]
    [TestCase(GraphicsQuality.Low, 1080, 648)]
    [TestCase(GraphicsQuality.Low, 2160, 720)]
    public void RenderScale_CapsLinesOnHighResolution(GraphicsQuality _quality, int _screen, int _lines)
    {
        Assert.AreEqual(_lines, GraphicsQualityPolicy.RenderScale(_quality, 1f, _screen) * _screen, 0.5f);
    }

    // 내장 그래픽은 메인 메모리를 나눠 써서 그래픽 메모리가 크게 나올 수 있다. 이름으로 가린다.
    [TestCase(0x8086, "Intel(R) UHD Graphics 620", GraphicsQuality.Low)]
    [TestCase(0x8086, "Intel(R) Iris(R) Xe Graphics", GraphicsQuality.Low)]
    [TestCase(0x8086, "Intel(R) Arc(TM) Graphics", GraphicsQuality.Low)]
    [TestCase(0x8086, "Intel(R) Arc(TM) A770 Graphics", GraphicsQuality.High)]
    [TestCase(0x8086, "Intel(R) Arc(TM) B580 Graphics", GraphicsQuality.High)]
    [TestCase(0x1002, "AMD Radeon(TM) Graphics", GraphicsQuality.Low)]
    [TestCase(0x1002, "AMD Radeon(TM) Vega 8 Graphics", GraphicsQuality.Low)]
    [TestCase(0x1002, "AMD Radeon(TM) RX Vega 11 Graphics", GraphicsQuality.Low)]
    [TestCase(0x1002, "AMD Radeon 780M Graphics", GraphicsQuality.Low)]
    [TestCase(0x1002, "AMD Radeon RX 6600", GraphicsQuality.High)]
    [TestCase(0x1002, "Radeon RX Vega 56", GraphicsQuality.High)]
    [TestCase(0x10DE, "NVIDIA GeForce RTX 4060 Laptop GPU", GraphicsQuality.High)]
    public void Default_IntegratedStartsLowEvenWithLargeMemory(int _vendor, string _name, GraphicsQuality _expected)
    {
        Assert.AreEqual(_expected, GraphicsQualityPolicy.Default(8000, _vendor, _name));
    }

    [Test]
    public void Default_WeakCardStartsLow()
    {
        Assert.AreEqual(GraphicsQuality.Low, GraphicsQualityPolicy.Default(1024, 0x10DE, "NVIDIA GeForce GT 1030"));
        Assert.AreEqual(GraphicsQuality.High, GraphicsQualityPolicy.Default(12000, 0x10DE, "NVIDIA GeForce RTX 3060"));
        // 메모리를 알 수 없으면 원래 모습으로 둔다.
        Assert.AreEqual(GraphicsQuality.High, GraphicsQualityPolicy.Default(0, 0, null));
    }
}
