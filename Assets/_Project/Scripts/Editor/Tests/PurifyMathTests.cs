using NUnit.Framework;

// 숲 정화 계산: 벤 비율 → 정화 정도, 숲 가운데에서 거리 → 오염 정도, 엔딩 초록 원.
public class PurifyMathTests
{
    [Test] public void Purity_ScalesFelledShareToMax() => Assert.AreEqual(0.175f, PurifyMath.Purity(500_000, 1_000_000, 0.35f), 1e-5f);
    [Test] public void Purity_ZeroTotal_IsZero() => Assert.AreEqual(0f, PurifyMath.Purity(10, 0, 0.35f));
    [Test] public void Purity_ClampsOverTotal() => Assert.AreEqual(0.35f, PurifyMath.Purity(2_000_000, 1_000_000, 0.35f), 1e-5f);
    [Test] public void DistanceCorruption_CenterIsNear() => Assert.AreEqual(0.25f, PurifyMath.DistanceCorruption(0f, 0.25f, 1250f), 1e-5f);
    [Test] public void DistanceCorruption_FarIsFull() => Assert.AreEqual(1f, PurifyMath.DistanceCorruption(2000f, 0.25f, 1250f), 1e-5f);
    [Test] public void RingFactor_NoRing_IsOne() => Assert.AreEqual(1f, PurifyMath.RingFactor(5f, 0f, 30f));
    [Test] public void RingFactor_InsideByEdge_IsZero() => Assert.AreEqual(0f, PurifyMath.RingFactor(70f, 100f, 30f), 1e-5f);
    [Test] public void RingFactor_OutsideRing_IsOne() => Assert.AreEqual(1f, PurifyMath.RingFactor(100f, 100f, 30f), 1e-5f);
    [Test] public void Corruption_CombinesAll() => Assert.AreEqual(0.625f * 0.5f, PurifyMath.Corruption(625f, 0.5f, 0f, 30f, 0.25f, 1250f), 1e-5f);
    [Test] public void Corruption_StrengthScales() => Assert.AreEqual(0.625f, PurifyMath.Corruption(625f, 0.5f, 0f, 30f, 0.25f, 1250f, 2f), 1e-5f);
    [Test] public void Corruption_StrengthClampsToOne() => Assert.AreEqual(1f, PurifyMath.Corruption(625f, 0.5f, 0f, 30f, 0.25f, 1250f, 4f), 1e-5f);
}
