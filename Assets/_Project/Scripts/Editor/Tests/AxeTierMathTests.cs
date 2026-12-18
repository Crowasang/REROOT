using NUnit.Framework;

// 도끼 단계 스탯 값 → 손에 들 도끼 모델 번호.
public class AxeTierMathTests
{
    [Test] public void ToIndex_Zero_Rustic() => Assert.AreEqual(0, AxeTierMath.ToIndex(0f, 5));
    [Test] public void ToIndex_Two_Second() => Assert.AreEqual(2, AxeTierMath.ToIndex(2f, 5));
    [Test] public void ToIndex_PastLast_ClampsToLast() => Assert.AreEqual(4, AxeTierMath.ToIndex(9f, 5));
    [Test] public void ToIndex_Negative_Zero() => Assert.AreEqual(0, AxeTierMath.ToIndex(-1f, 5));
    [Test] public void ToIndex_Fraction_FloorsDown() => Assert.AreEqual(1, AxeTierMath.ToIndex(1.99f, 5));
    [Test] public void ToIndex_NoModels_Zero() => Assert.AreEqual(0, AxeTierMath.ToIndex(3f, 0));
}
