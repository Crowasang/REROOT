using NUnit.Framework;
using UnityEngine;

// 무너짐 연출 계산: 시작은 원래 크기, 끝은 0, 중간엔 납작, 흔들림은 끝나면 0.
public class CrumbleCurveTests
{
    private const float WOBBLE = 0.25f;
    private const float GROWTH = 0.2f;
    private const float TILT = 8f;

    [Test]
    public void Start_IsOriginalSizeAndUpright()
    {
        CrumbleCurve.Pose _pose = CrumbleCurve.Evaluate(0f, WOBBLE, GROWTH, TILT);
        Assert.AreEqual(Vector3.one, _pose.Scale);
        Assert.AreEqual(0f, _pose.TiltDegrees, 1e-5f);
    }

    [Test]
    public void End_IsZeroSize()
    {
        CrumbleCurve.Pose _pose = CrumbleCurve.Evaluate(1f, WOBBLE, GROWTH, TILT);
        Assert.AreEqual(0f, _pose.Scale.x, 1e-5f);
        Assert.AreEqual(0f, _pose.Scale.y, 1e-5f);
        Assert.AreEqual(0f, _pose.Scale.z, 1e-5f);
    }

    [Test]
    public void Wobble_KeepsOriginalSize()
    {
        CrumbleCurve.Pose _pose = CrumbleCurve.Evaluate(WOBBLE * 0.5f, WOBBLE, GROWTH, TILT);
        Assert.AreEqual(Vector3.one, _pose.Scale);
    }

    [Test]
    public void Middle_IsFlatterThanWide()
    {
        CrumbleCurve.Pose _pose = CrumbleCurve.Evaluate(0.6f, WOBBLE, GROWTH, TILT);
        Assert.Less(_pose.Scale.y, _pose.Scale.x);
        Assert.Less(_pose.Scale.y, 1f);
    }

    [Test]
    public void Tilt_GrowsTowardEnd()
    {
        Assert.AreEqual(TILT, CrumbleCurve.Evaluate(1f, WOBBLE, GROWTH, TILT).TiltDegrees, 1e-4f);
    }

    [Test]
    public void SizeNeverNegative()
    {
        for (float _t = 0f; _t <= 1f; _t += 0.05f)
        {
            CrumbleCurve.Pose _pose = CrumbleCurve.Evaluate(_t, WOBBLE, GROWTH, TILT);
            Assert.GreaterOrEqual(_pose.Scale.x, 0f);
            Assert.GreaterOrEqual(_pose.Scale.y, 0f);
        }
    }

    [Test]
    public void WobbleOffset_ZeroAfterWobble()
    {
        Assert.AreEqual(0f, CrumbleCurve.WobbleOffset(WOBBLE, WOBBLE, 0.1f));
        Assert.AreEqual(0f, CrumbleCurve.WobbleOffset(0.9f, WOBBLE, 0.1f));
    }

    [Test]
    public void WobbleOffset_BoundedByStrength()
    {
        for (float _t = 0f; _t < WOBBLE; _t += 0.01f)
        {
            Assert.LessOrEqual(Mathf.Abs(CrumbleCurve.WobbleOffset(_t, WOBBLE, 0.1f)), 0.1f + 1e-5f);
        }
    }
}
