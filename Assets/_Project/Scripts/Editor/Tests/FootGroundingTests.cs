using NUnit.Framework;

// 디딘 발 맞추기: 뜨면 내리고, 묻히면 올리고, 이미 맞으면 그대로, 너무 크게는 안 옮긴다.
public class FootGroundingTests
{
    private const float REST = 0.165f;
    private const float MAX = 0.2f;

    [Test]
    public void FloatingFoot_LowersBody()
    {
        Assert.AreEqual(REST - 0.08f, FootGrounding.Offset(REST, 0.08f, 0f, REST, MAX), 1e-5f);
    }

    [Test]
    public void SunkenFoot_RaisesBody()
    {
        Assert.AreEqual(REST + 0.09f, FootGrounding.Offset(REST, -0.09f, 0f, REST, MAX), 1e-5f);
    }

    [Test]
    public void AlreadyCorrected_Stays()
    {
        Assert.AreEqual(REST - 0.08f, FootGrounding.Offset(REST - 0.08f, 0f, 0f, REST, MAX), 1e-5f);
    }

    [Test]
    public void Jumping_FollowsPlayerHeight()
    {
        // 점프는 플레이어 전체가 올라가므로 발밑 높이도 같이 올라가 몸 높이는 그대로다.
        Assert.AreEqual(REST, FootGrounding.Offset(REST, 1.3f, 1.3f, REST, MAX), 1e-5f);
    }

    [Test]
    public void HugeError_IsLimited()
    {
        Assert.AreEqual(REST - MAX, FootGrounding.Offset(REST, 5f, 0f, REST, MAX), 1e-5f);
        Assert.AreEqual(REST + MAX, FootGrounding.Offset(REST, -5f, 0f, REST, MAX), 1e-5f);
    }
}
