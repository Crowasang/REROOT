using NUnit.Framework;

// 세계수 베기: (접속 인원 × 사람당 횟수)번 맞으면 한 번만 쓰러진다. 마지막에 친 사람을 기억한다.
public class WorldTreeHitLedgerTests
{
    private static bool HitTimes(WorldTreeHitLedger _ledger, int _times, int _players, ulong _attacker = 1)
    {
        bool _felled = false;
        for (int i = 0; i < _times; i++)
        {
            _felled = _ledger.Hit(_attacker, _players, 10);
        }

        return _felled;
    }

    [Test]
    public void Hit_FellsAtPlayersTimesPerPlayer()
    {
        WorldTreeHitLedger _ledger = new();

        Assert.IsFalse(HitTimes(_ledger, 19, 2));
        Assert.IsTrue(_ledger.Hit(1, 2, 10));
    }

    [Test]
    public void Hit_TrueOnlyOnce()
    {
        WorldTreeHitLedger _ledger = new();
        HitTimes(_ledger, 20, 2);

        Assert.IsFalse(_ledger.Hit(1, 2, 10));
    }

    [Test]
    public void Hit_RemembersLastHitter()
    {
        WorldTreeHitLedger _ledger = new();
        _ledger.Hit(3, 2, 10);
        _ledger.Hit(7, 2, 10);

        Assert.AreEqual(7UL, _ledger.LastHitter);
        Assert.AreEqual(2, _ledger.Hits);
    }

    [Test]
    public void Hit_PlayerLeaves_FellsSooner()
    {
        WorldTreeHitLedger _ledger = new();
        HitTimes(_ledger, 15, 2);

        Assert.IsTrue(_ledger.Hit(1, 1, 10));
    }

    [Test]
    public void Hit_ZeroPlayers_CountsAsOne()
    {
        WorldTreeHitLedger _ledger = new();

        Assert.IsFalse(HitTimes(_ledger, 9, 0));
        Assert.IsTrue(_ledger.Hit(1, 0, 10));
    }

    // 금이 뻗은 정도 = 맞은 비율. 다 맞으면 1, 되돌리면 0.
    [Test]
    public void Ratio_HitsOverNeeded()
    {
        WorldTreeHitLedger _ledger = new();
        Assert.AreEqual(0f, _ledger.Ratio(2, 10), 1e-5f);

        HitTimes(_ledger, 5, 2);
        Assert.AreEqual(0.25f, _ledger.Ratio(2, 10), 1e-5f);

        HitTimes(_ledger, 15, 2);
        Assert.AreEqual(1f, _ledger.Ratio(2, 10), 1e-5f);
        Assert.AreEqual(1f, _ledger.Ratio(4, 10), 1e-5f, "쓰러진 뒤 인원이 늘어도 그대로");

        _ledger.Reset();
        Assert.AreEqual(0f, _ledger.Ratio(2, 10), 1e-5f);
    }

    [Test]
    public void Reset_ClearsHits()
    {
        WorldTreeHitLedger _ledger = new();
        HitTimes(_ledger, 20, 2);

        _ledger.Reset();

        Assert.AreEqual(0, _ledger.Hits);
        Assert.IsFalse(HitTimes(_ledger, 19, 2));
        Assert.IsTrue(_ledger.Hit(1, 2, 10));
    }
}
