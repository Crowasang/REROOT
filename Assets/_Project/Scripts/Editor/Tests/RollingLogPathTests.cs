using NUnit.Framework;
using UnityEngine;

public class RollingLogPathTests
{
    [Test]
    public void Reach_OpenForest_KeepsFullLength()
    {
        Assert.AreEqual(30f, RollingLogPath.Reach(new Vector3(0f, 0f, 50f), Vector3.forward, 30f, 12f), 0.001f);
    }

    [Test]
    public void Reach_TowardClearing_StopsAtItsEdge()
    {
        // 분쇄기가 있는 공터를 가로질러 굴러가지 않는다.
        Assert.AreEqual(8f, RollingLogPath.Reach(new Vector3(0f, 0f, 20f), Vector3.back, 30f, 12f), 0.001f);
    }

    [Test]
    public void Reach_InsideClearingHeadingOut_KeepsFullLength()
    {
        Assert.AreEqual(30f, RollingLogPath.Reach(new Vector3(0f, 0f, 11f), Vector3.forward, 30f, 12f), 0.001f);
    }

    [Test]
    public void Reach_InsideClearingHeadingIn_IsZero()
    {
        Assert.AreEqual(0f, RollingLogPath.Reach(new Vector3(0f, 0f, 11f), Vector3.back, 30f, 12f), 0.001f);
    }

    [Test]
    public void Reach_PassingBesideClearing_KeepsFullLength()
    {
        Assert.AreEqual(60f, RollingLogPath.Reach(new Vector3(20f, 0f, -30f), Vector3.forward, 60f, 12f), 0.001f);
    }

    [Test]
    public void StopAt_EndsJustPastLastTree()
    {
        Assert.AreEqual(12f, RollingLogPath.StopAt(10f, 30f, 2f), 0.001f);
        Assert.AreEqual(30f, RollingLogPath.StopAt(29.5f, 30f, 2f), 0.001f);
    }

    [Test]
    public void Degrees_OneCircumference_IsOneTurn()
    {
        Assert.AreEqual(360f, RollingLogPath.Degrees(2f * Mathf.PI * 0.8f, 0.8f), 0.01f);
    }

    [Test]
    public void LogRadius_GrowsWithWidth_WithinLimits()
    {
        Assert.AreEqual(0.5f, RollingLogPath.LogRadius(1f, 0.15f, 0.5f, 1.6f), 0.001f);
        Assert.AreEqual(0.9f, RollingLogPath.LogRadius(6f, 0.15f, 0.5f, 1.6f), 0.001f);
        Assert.AreEqual(1.6f, RollingLogPath.LogRadius(40f, 0.15f, 0.5f, 1.6f), 0.001f);
    }
}
