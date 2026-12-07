using NUnit.Framework;

// 나무 번호별로 마지막에 친 사람을 기억했다가, 쓰러지면 한 번만 꺼내 주는지 확인한다.
public class TreeFellerLedgerTests
{
    [Test]
    public void TryTake_AfterRecord_ReturnsLastHitter()
    {
        TreeFellerLedger _ledger = new();
        _ledger.Record(3, 10);
        _ledger.Record(3, 20);

        Assert.IsTrue(_ledger.TryTake(3, out ulong _clientId));
        Assert.AreEqual(20UL, _clientId);
    }

    [Test]
    public void TryTake_Twice_SecondFails()
    {
        TreeFellerLedger _ledger = new();
        _ledger.Record(3, 10);
        _ledger.TryTake(3, out _);

        Assert.IsFalse(_ledger.TryTake(3, out _));
    }

    [Test]
    public void TryTake_WithoutRecord_Fails()
    {
        TreeFellerLedger _ledger = new();
        _ledger.Record(1, 10);

        Assert.IsFalse(_ledger.TryTake(2, out _));
    }

    [Test]
    public void Clear_ForgetsAll()
    {
        TreeFellerLedger _ledger = new();
        _ledger.Record(1, 10);
        _ledger.Clear();

        Assert.IsFalse(_ledger.TryTake(1, out _));
    }
}
