using NUnit.Framework;
using UnityEngine;

// 튀는 연출 계산: 맞자마자 길쭉해져 솟고, 가운데서 가장 높고, 끝에서 크기 0으로 사라진다.
public class TreePopCurveTests
{
    private const float STRETCH = 0.3f;
    private const float SHRINK = 0.55f;

    [Test]
    public void Start_IsOnGround_AndStretchedUp()
    {
        TreePopCurve.Pose _pose = TreePopCurve.Evaluate(0f, STRETCH, SHRINK);
        Assert.AreEqual(0f, _pose.Height, 1e-5f);
        Assert.AreEqual(0f, _pose.Forward, 1e-5f);
        Assert.AreEqual(1f + STRETCH, _pose.Scale.y, 1e-5f);
        Assert.Less(_pose.Scale.x, 1f);
    }

    [Test]
    public void Middle_IsHighest_AndOriginalSize()
    {
        TreePopCurve.Pose _pose = TreePopCurve.Evaluate(0.5f, STRETCH, SHRINK);
        Assert.AreEqual(1f, _pose.Height, 1e-5f);
        Assert.AreEqual(Vector3.one, _pose.Scale);
    }

    [Test]
    public void End_IsGone_AndFullyMoved()
    {
        TreePopCurve.Pose _pose = TreePopCurve.Evaluate(1f, STRETCH, SHRINK);
        Assert.AreEqual(0f, _pose.Scale.magnitude, 1e-5f);
        Assert.AreEqual(1f, _pose.Forward, 1e-5f);
        Assert.AreEqual(1f, _pose.Spin, 1e-5f);
    }

    [Test]
    public void AfterShrinkStart_GetsSmaller()
    {
        float _before = TreePopCurve.Evaluate(0.7f, STRETCH, SHRINK).Scale.x;
        float _after = TreePopCurve.Evaluate(0.85f, STRETCH, SHRINK).Scale.x;
        Assert.Less(_after, _before);
        Assert.Less(_before, 1f);
    }
}
