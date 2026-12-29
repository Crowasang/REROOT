using NUnit.Framework;
using UnityEngine;

// 협동 플레이어 애니 계산: 이동 빠르기 비율과 베기 재생 속도.
public class PlayerAnimationMathTests
{
    private const float MOVE_SPEED = 5f;
    private const float FRAME = 1f / 120f;
    private const float SMOOTH_TIME = 0.15f;

    [Test]
    public void SpeedRatio_FullSpeed_IsOne()
    {
        Assert.AreEqual(1f, PlayerAnimationMath.SpeedRatio(5f, 5f), 1e-4f);
    }

    [Test]
    public void SpeedRatio_ClampsToOne()
    {
        // 순간이동(스폰 자리로 옮김)처럼 크게 움직인 프레임도 1을 넘지 않는다.
        Assert.AreEqual(1f, PlayerAnimationMath.SpeedRatio(100f, 5f), 1e-4f);
    }

    [Test]
    public void SpeedRatio_ZeroMoveSpeed_IsZero()
    {
        Assert.AreEqual(0f, PlayerAnimationMath.SpeedRatio(3f, 0f), 1e-4f);
    }

    // 엔딩에서 걸어올 때는 이동 속도 강화와 상관없이 걷기 동작이 다 나온다.
    [Test]
    public void WalkRatio_AtPace_IsWalkClip()
    {
        Assert.AreEqual(PlayerAnimationMath.WALK_RATIO, PlayerAnimationMath.WalkRatio(0.9f, 0.9f), 1e-4f);
        Assert.AreEqual(PlayerAnimationMath.WALK_RATIO, PlayerAnimationMath.WalkRatio(30f, 0.9f), 1e-4f);
        Assert.AreEqual(0f, PlayerAnimationMath.WalkRatio(0f, 0.9f), 1e-4f);
    }

    // 발이 미끄러지지 않게 빠른 만큼 발을 빨리 놀린다. 멈추면 원래 빠르기(심는 동작이 빨라지지 않게).
    [Test]
    public void WalkPlayback_FollowsPace()
    {
        Assert.AreEqual(2f, PlayerAnimationMath.WalkPlayback(PlayerAnimationMath.WALK_CLIP_SPEED * 2f, 5f), 1e-4f);
        Assert.AreEqual(1f, PlayerAnimationMath.WalkPlayback(0f, 5f), 1e-4f);
        Assert.AreEqual(1f / PlayerAnimationMath.WALK_CLIP_SPEED, PlayerAnimationMath.WalkPlayback(100f, 1f), 1e-4f);
    }

    // 순간이동한 뒤 제자리에서 달리지 않는다.
    [Test]
    public void SmoothedSpeed_Teleport_IsNotRunning()
    {
        Assert.AreEqual(0f, PlayerAnimationMath.SmoothedSpeed(0f, new Vector3(600f, 0f, 0f), FRAME, SMOOTH_TIME), 1e-4f);
    }

    [Test]
    public void SmoothedSpeed_IgnoresVertical()
    {
        Assert.AreEqual(0f, PlayerAnimationMath.SmoothedSpeed(0f, new Vector3(0f, 3f, 0f), 1f, SMOOTH_TIME), 1e-4f);
    }

    [Test]
    public void SmoothedSpeed_BurstyNetworkDeltas_StayNearFullSpeed()
    {
        // 다른 사람 위치는 네트워크로 몰려 와서 한 프레임은 안 움직이고 다음 프레임에 두 배 움직인다.
        // 그래도 달리는 중이면 비율이 1 근처에서 흔들리지 않아야 한다(대기 자세가 섞여 끊겨 보이지 않게).
        float _speed = 0f;
        float _minRatio = 1f;
        for (int _frame = 0; _frame < 240; _frame++)
        {
            float _step = _frame % 2 == 0 ? 0f : MOVE_SPEED * FRAME * 2f;
            _speed = PlayerAnimationMath.SmoothedSpeed(_speed, new Vector3(_step, 0f, 0f), FRAME, SMOOTH_TIME);
            if (_frame >= 120)
            {
                _minRatio = Mathf.Min(_minRatio, PlayerAnimationMath.SpeedRatio(_speed, MOVE_SPEED));
            }
        }

        Assert.Greater(_minRatio, 0.9f);
    }

    [Test]
    public void SmoothedSpeed_Stopped_DecaysToZero()
    {
        float _speed = MOVE_SPEED;
        for (int _frame = 0; _frame < 120; _frame++)
        {
            _speed = PlayerAnimationMath.SmoothedSpeed(_speed, Vector3.zero, FRAME, SMOOTH_TIME);
        }

        Assert.Less(PlayerAnimationMath.SpeedRatio(_speed, MOVE_SPEED), 0.05f);
    }

    [Test]
    public void SmoothedSpeed_ZeroDeltaTime_KeepsCurrent()
    {
        Assert.AreEqual(2f, PlayerAnimationMath.SmoothedSpeed(2f, new Vector3(1f, 0f, 0f), 0f, SMOOTH_TIME), 1e-4f);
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
