using NUnit.Framework;
using UnityEngine;

// 협동 플레이어 애니 계산: 이동 빠르기 비율과 베기 재생 속도.
public class PlayerAnimationMathTests
{
    [Test]
    public void NormalizedSpeed_FullSpeed_IsOne()
    {
        Assert.AreEqual(1f, PlayerAnimationMath.NormalizedSpeed(new Vector3(5f, 0f, 0f), 1f, 5f), 1e-4f);
    }

    [Test]
    public void NormalizedSpeed_IgnoresVertical()
    {
        Assert.AreEqual(0f, PlayerAnimationMath.NormalizedSpeed(new Vector3(0f, 3f, 0f), 1f, 5f), 1e-4f);
    }

    [Test]
    public void NormalizedSpeed_ClampsToOne()
    {
        // 순간이동(스폰 자리로 옮김)처럼 크게 움직인 프레임도 1을 넘지 않는다.
        Assert.AreEqual(1f, PlayerAnimationMath.NormalizedSpeed(new Vector3(100f, 0f, 0f), 0.016f, 5f), 1e-4f);
    }

    [TestCase(0f, 5f)]
    [TestCase(0.016f, 0f)]
    public void NormalizedSpeed_ZeroTimeOrSpeed_IsZero(float _deltaTime, float _moveSpeed)
    {
        Assert.AreEqual(0f, PlayerAnimationMath.NormalizedSpeed(new Vector3(1f, 0f, 0f), _deltaTime, _moveSpeed), 1e-4f);
    }

    [Test]
    public void ChopPlaybackSpeed_FitsClipInOneSwing()
    {
        // 클립 2초, 초당 1.5번 휘두르기 → 한 번(0.667초)에 클립이 끝나야 하므로 3배속.
        Assert.AreEqual(3f, PlayerAnimationMath.ChopPlaybackSpeed(2f, 1.5f), 1e-4f);
    }

    [Test]
    public void ChopPlaybackSpeed_NoAttackSpeedYet_IsOne()
    {
        // 참가자는 호스트 값이 오기 전 0을 볼 수 있다. 멈추지 않고 원래 속도로 튼다.
        Assert.AreEqual(1f, PlayerAnimationMath.ChopPlaybackSpeed(2f, 0f), 1e-4f);
    }
}
