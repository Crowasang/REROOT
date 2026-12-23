using NUnit.Framework;

// 그래픽 품질: 높음은 에셋 값 그대로, 낮출수록 가벼워지고, 약한 그래픽 카드는 낮음으로 시작한다.
public class GraphicsQualityPolicyTests
{
    [Test]
    public void High_KeepsAssetValues()
    {
        Assert.AreEqual(1f, GraphicsQualityPolicy.RenderScale(GraphicsQuality.High, 1f));
        Assert.AreEqual(30f, GraphicsQualityPolicy.ShadowDistance(GraphicsQuality.High, 30f));
        Assert.AreEqual(2, GraphicsQualityPolicy.ShadowCascades(GraphicsQuality.High, 2));
        Assert.AreEqual(4, GraphicsQualityPolicy.Msaa(GraphicsQuality.High, 4));
    }

    [Test]
    public void Lower_IsLighter()
    {
        float _medium = GraphicsQualityPolicy.RenderScale(GraphicsQuality.Medium, 1f);
        Assert.Less(_medium, 1f);
        Assert.Less(GraphicsQualityPolicy.RenderScale(GraphicsQuality.Low, 1f), _medium);
        Assert.Less(GraphicsQualityPolicy.ShadowDistance(GraphicsQuality.Medium, 30f), 30f);
        Assert.AreEqual(0f, GraphicsQualityPolicy.ShadowDistance(GraphicsQuality.Low, 30f));
        Assert.AreEqual(1, GraphicsQualityPolicy.Msaa(GraphicsQuality.Medium, 4));
    }

    [Test]
    public void Default_WeakCardStartsLow()
    {
        Assert.AreEqual(GraphicsQuality.Low, GraphicsQualityPolicy.Default(1024));
        Assert.AreEqual(GraphicsQuality.High, GraphicsQualityPolicy.Default(12000));
        // 메모리를 알 수 없으면 원래 모습으로 둔다.
        Assert.AreEqual(GraphicsQuality.High, GraphicsQualityPolicy.Default(0));
    }
}
