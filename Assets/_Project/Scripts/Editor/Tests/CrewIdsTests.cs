using NUnit.Framework;

// 일꾼 번호(타격 기록용 id)는 플레이어 clientId와 겹치지 않는다.
public class CrewIdsTests
{
    [Test]
    public void ToAttackerId_RoundTrips()
    {
        Assert.IsTrue(CrewIds.TryGetSlot(CrewIds.ToAttackerId(3), out int _slot));
        Assert.AreEqual(3, _slot);
    }

    [Test]
    public void PlayerClientIds_AreNotCrew()
    {
        foreach (ulong _id in new ulong[] { 0, 1, 2, 3, 1000 })
        {
            Assert.IsFalse(CrewIds.TryGetSlot(_id, out _));
        }
    }

    [Test]
    public void SlotsBeyondMax_AreNotCrew()
    {
        Assert.IsFalse(CrewIds.TryGetSlot(ulong.MaxValue - CrewIds.MAX_SLOTS, out _));
    }
}
