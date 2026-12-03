using NUnit.Framework;
using UnityEngine;

// 1인칭 이동: 입력(W = 앞)을 바라보는 yaw만큼 돌린 수평 속도. 대각선도 같은 빠르기.
public class FirstPersonMoveTests
{
    [Test]
    public void Forward_Yaw90_MovesPlusX()
    {
        Vector3 _v = FirstPersonMove.Velocity(new Vector2(0f, 1f), 90f, 5f);
        Assert.AreEqual(5f, _v.x, 1e-4f);
        Assert.AreEqual(0f, _v.z, 1e-4f);
    }

    [Test]
    public void Diagonal_IsNormalized() => Assert.AreEqual(5f, FirstPersonMove.Velocity(new Vector2(1f, 1f), 0f, 5f).magnitude, 1e-4f);

    [Test]
    public void NoInput_Zero() => Assert.AreEqual(Vector3.zero, FirstPersonMove.Velocity(Vector2.zero, 30f, 5f));

    [Test]
    public void Velocity_IsHorizontal() => Assert.AreEqual(0f, FirstPersonMove.Velocity(new Vector2(1f, 1f), 45f, 5f).y, 1e-4f);
}
