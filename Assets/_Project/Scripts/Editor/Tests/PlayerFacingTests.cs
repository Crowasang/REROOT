using NUnit.Framework;
using UnityEngine;

// 바라보는 방향 규칙: 움직이면 그쪽을 보고, 베는 동안에는 고정된다.
public class PlayerFacingTests
{
    [Test]
    public void Move_UpdatesDirection()
    {
        PlayerFacing _facing = new(Vector3.back);

        _facing.OnMove(Vector3.right);

        Assert.AreEqual(Vector3.right, _facing.Direction);
    }

    [Test]
    public void TinyMove_KeepsDirection()
    {
        PlayerFacing _facing = new(Vector3.back);

        _facing.OnMove(new Vector3(0.05f, 0f, 0f));

        Assert.AreEqual(Vector3.back, _facing.Direction);
    }

    [Test]
    public void Locked_MoveKeepsDirection()
    {
        PlayerFacing _facing = new(Vector3.forward);
        _facing.Lock();

        _facing.OnMove(Vector3.back);

        Assert.IsTrue(_facing.IsLocked);
        Assert.AreEqual(Vector3.forward, _facing.Direction);
    }

    [Test]
    public void UnlockWhileMoving_FacesMove()
    {
        PlayerFacing _facing = new(Vector3.forward);
        _facing.Lock();
        _facing.OnMove(Vector3.back);

        _facing.Unlock(Vector3.back);

        Assert.IsFalse(_facing.IsLocked);
        Assert.AreEqual(Vector3.back, _facing.Direction);
    }

    [Test]
    public void Aim_WhileLocked_ChangesDirection()
    {
        PlayerFacing _facing = new(Vector3.forward);
        _facing.Lock();

        _facing.Aim(Vector3.right * 3f);

        Assert.IsTrue(_facing.IsLocked);
        Assert.AreEqual(Vector3.right, _facing.Direction);
    }

    [Test]
    public void Aim_Zero_KeepsDirection()
    {
        PlayerFacing _facing = new(Vector3.forward);

        _facing.Aim(Vector3.zero);

        Assert.AreEqual(Vector3.forward, _facing.Direction);
    }

    [Test]
    public void UnlockStanding_KeepsDirection()
    {
        PlayerFacing _facing = new(Vector3.forward);
        _facing.Lock();

        _facing.Unlock(Vector3.zero);

        Assert.AreEqual(Vector3.forward, _facing.Direction);
    }
}
