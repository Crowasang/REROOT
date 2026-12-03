using NUnit.Framework;
using UnityEngine;

// 협동 스폰 위치: 호스트(0번)는 가운데, 다른 사람은 가운데 둘레에 조금씩 떨어져 선다.
public class SpawnOffsetTests
{
    [Test]
    public void Host_AtCenter() => Assert.AreEqual(Vector3.zero, SpawnOffset.For(0, 1.5f));

    [Test]
    public void Client_AtSpacing() => Assert.AreEqual(1.5f, SpawnOffset.For(1, 1.5f).magnitude, 1e-4f);

    [Test]
    public void Clients_DoNotOverlap() => Assert.Greater(Vector3.Distance(SpawnOffset.For(1, 1.5f), SpawnOffset.For(2, 1.5f)), 1f);

    [Test]
    public void Offset_IsHorizontal() => Assert.AreEqual(0f, SpawnOffset.For(3, 1.5f).y, 1e-4f);
}
