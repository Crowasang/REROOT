using NUnit.Framework;
using UnityEngine;

// 목재 순간이동 반짝임: 보는 카메라 코앞에서는 터뜨리지 않고, 떨어진 자리(분쇄기, 다른 사람)에서는 터뜨린다
public class WarpBurstRuleTests
{
    private static readonly Vector3 EYE = new(10f, 1.2f, 5f);

    [Test]
    public void IsVisible_AtMyOwnBody_False()
    {
        Assert.IsFalse(WarpBurstRule.IsVisible(new Vector3(10f, 1f, 5f), EYE, 4f));
    }

    [Test]
    public void IsVisible_CloserThanMinDistance_False()
    {
        Assert.IsFalse(WarpBurstRule.IsVisible(EYE + Vector3.forward * 3.9f, EYE, 4f));
    }

    [Test]
    public void IsVisible_FarEnough_True()
    {
        Assert.IsTrue(WarpBurstRule.IsVisible(EYE + Vector3.forward * 4f, EYE, 4f));
        Assert.IsTrue(WarpBurstRule.IsVisible(new Vector3(0f, 3f, -200f), EYE, 4f));
    }
}
