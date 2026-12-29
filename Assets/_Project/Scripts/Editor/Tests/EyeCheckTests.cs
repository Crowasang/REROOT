using NUnit.Framework;
using UnityEngine;

// 타격을 받아 줄 눈 위치: 서버의 몸이 뒤처지는 만큼 빨리 달릴 때 더 멀어도 받는다.
public class EyeCheckTests
{
    private const float MAX_DISTANCE = 3f;
    private const float LAG = 0.2f;

    // 신발 강화를 다 산 참가자가 전속력으로 달리며 베면 서버의 몸이 약 4m 뒤에 있어 타격이 버려지던 버그
    [Test]
    public void FastRunner_BodyLagsBehind_IsAccepted()
    {
        Assert.IsTrue(EyeCheck.IsNearBody(new Vector3(0f, 1.6f, 4f), Vector3.zero, MAX_DISTANCE, 37.8f, LAG));
    }

    [Test]
    public void StandingClose_IsAccepted()
    {
        Assert.IsTrue(EyeCheck.IsNearBody(new Vector3(0f, 1.6f, 0.5f), Vector3.zero, MAX_DISTANCE, 0f, LAG));
    }

    [Test]
    public void FarFromBody_IsRejected()
    {
        Assert.IsFalse(EyeCheck.IsNearBody(new Vector3(0f, 1.6f, 6f), Vector3.zero, MAX_DISTANCE, 7f, LAG));
        Assert.IsFalse(EyeCheck.IsNearBody(new Vector3(0f, 1.6f, 30f), Vector3.zero, MAX_DISTANCE, 37.8f, LAG));
    }
}
