using NUnit.Framework;
using UnityEngine;

// 이동 입력(WASD)을 카메라 좌우 회전 기준의 월드 방향으로 바꾼다. W = 화면 위쪽.
public class MoveBasisTests
{
    private static void AssertDirection(Vector3 _expected, Vector3 _actual)
    {
        Assert.Less(Vector3.Distance(_expected, _actual), 0.001f, $"기대 {_expected}, 실제 {_actual}");
    }

    [Test]
    public void NoRotation_UpIsForward()
    {
        AssertDirection(Vector3.forward, MoveBasis.ToWorld(new Vector2(0f, 1f), Quaternion.identity));
    }

    [Test]
    public void Yaw45_UpIsScreenUp()
    {
        AssertDirection(new Vector3(0.7071f, 0f, 0.7071f), MoveBasis.ToWorld(new Vector2(0f, 1f), Quaternion.Euler(0f, 45f, 0f)));
    }

    [Test]
    public void Yaw45_RightIsScreenRight()
    {
        AssertDirection(new Vector3(0.7071f, 0f, -0.7071f), MoveBasis.ToWorld(new Vector2(1f, 0f), Quaternion.Euler(0f, 45f, 0f)));
    }

    [Test]
    public void Diagonal_ClampedToOne()
    {
        Assert.AreEqual(1f, MoveBasis.ToWorld(new Vector2(1f, 1f), Quaternion.identity).magnitude, 0.001f);
    }
}
