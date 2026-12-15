using NUnit.Framework;
using UnityEngine;

// 점프 계산: 뛰는 속도는 정한 높이까지 닿게, 공중에서는 중력을 줄여 붕 뜨게, 착지 직전·발 뗀 직후 누름도 받아 준다.
public class FirstPersonJumpTests
{
    [Test]
    public void LaunchSpeed_ReachesHeight_WithReducedGravity()
    {
        float _v = FirstPersonJump.LaunchSpeed(1.6f, 9.81f, 0.6f);
        // 줄어든 중력(9.81 × 0.6)으로 올라가면 정확히 1.6m에서 멈춘다.
        Assert.AreEqual(1.6f, _v * _v / (2f * 9.81f * 0.6f), 1e-4f);
    }

    [Test]
    public void LaunchSpeed_ZeroHeight_IsZero() => Assert.AreEqual(0f, FirstPersonJump.LaunchSpeed(0f, 9.81f, 0.6f));

    [Test]
    public void AirLift_HalfScale_CancelsHalfGravity()
    {
        Vector3 _lift = FirstPersonJump.AirLift(new Vector3(0f, -10f, 0f), 0.5f);
        Assert.AreEqual(5f, _lift.y, 1e-4f);
    }

    [Test]
    public void AirLift_FullScale_IsZero() => Assert.AreEqual(Vector3.zero, FirstPersonJump.AirLift(new Vector3(0f, -10f, 0f), 1f));

    [Test]
    public void CanJump_PressedJustBeforeLanding_True() => Assert.IsTrue(FirstPersonJump.CanJump(0.05f, 0f, 0.12f, 0.1f));

    [Test]
    public void CanJump_PressedLongAgo_False() => Assert.IsFalse(FirstPersonJump.CanJump(0.3f, 0f, 0.12f, 0.1f));

    [Test]
    public void CanJump_JustWalkedOffEdge_True() => Assert.IsTrue(FirstPersonJump.CanJump(0f, 0.08f, 0.12f, 0.1f));

    [Test]
    public void CanJump_InAirLongTime_False() => Assert.IsFalse(FirstPersonJump.CanJump(0f, 0.5f, 0.12f, 0.1f));
}
