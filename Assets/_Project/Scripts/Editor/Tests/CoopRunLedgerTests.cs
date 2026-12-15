using NUnit.Framework;

// 협동 환생 규칙: 돈으로 사는 REROOT, 벤 나무 수로 씨앗, 환생 횟수 상한 없음, 호스트 시작 전까지 한 번만.
public class CoopRunLedgerTests
{
    private static CoopRunLedger CreateLedger()
    {
        return new CoopRunLedger(100, 2f, 10);
    }

    private static void Fell(CoopRunLedger _ledger, int _count)
    {
        for (int i = 0; i < _count; i++)
        {
            _ledger.CountFelled();
        }
    }

    private static void RerootAndStart(CoopRunLedger _ledger)
    {
        _ledger.TryReroot(long.MaxValue, out _, out _);
        _ledger.TryStart();
    }

    [Test]
    public void RerootCost_GrowsWithPrestige()
    {
        CoopRunLedger _ledger = CreateLedger();
        Assert.AreEqual(100, _ledger.RerootCost);

        RerootAndStart(_ledger);
        Assert.AreEqual(200, _ledger.RerootCost);

        RerootAndStart(_ledger);
        Assert.AreEqual(400, _ledger.RerootCost);
    }

    [Test]
    public void SeedsPreview_FloorsTreesPerSeed()
    {
        CoopRunLedger _ledger = CreateLedger();
        Fell(_ledger, 25);

        Assert.AreEqual(2, _ledger.SeedsPreview);
    }

    [Test]
    public void SeedsPreview_ZeroTreesPerSeed_ReturnsZero()
    {
        CoopRunLedger _ledger = new(100, 2f, 0);
        Fell(_ledger, 25);

        Assert.AreEqual(0, _ledger.SeedsPreview);
    }

    [Test]
    public void TryReroot_NotEnoughMoney_Fails()
    {
        CoopRunLedger _ledger = CreateLedger();

        Assert.IsFalse(_ledger.TryReroot(99, out _, out _));
        Assert.AreEqual(CoopRunState.Playing, _ledger.State);
        Assert.AreEqual(0, _ledger.PrestigeCount);
    }

    [Test]
    public void TryReroot_Enough_ReturnsCostAndSeeds()
    {
        CoopRunLedger _ledger = CreateLedger();
        Fell(_ledger, 30);

        Assert.IsTrue(_ledger.TryReroot(100, out long _cost, out int _seeds));
        Assert.AreEqual(100, _cost);
        Assert.AreEqual(3, _seeds);
        Assert.AreEqual(CoopRunState.Rerooting, _ledger.State);
        Assert.AreEqual(0, _ledger.TreesFelled);
        Assert.AreEqual(1, _ledger.PrestigeCount);
    }

    [Test]
    public void TryReroot_WhileRerooting_Fails()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.TryReroot(100, out _, out _);

        Assert.IsFalse(_ledger.TryReroot(1000, out _, out _));
        Assert.AreEqual(1, _ledger.PrestigeCount);
    }

    [Test]
    public void CountFelled_WhileRerooting_Ignored()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.TryReroot(100, out _, out _);

        _ledger.CountFelled();

        Assert.AreEqual(0, _ledger.TreesFelled);
    }

    [Test]
    public void TryStart_OnlyFromRerooting()
    {
        CoopRunLedger _ledger = CreateLedger();
        Assert.IsFalse(_ledger.TryStart());

        _ledger.TryReroot(100, out _, out _);

        Assert.IsTrue(_ledger.TryStart());
        Assert.AreEqual(CoopRunState.Playing, _ledger.State);
    }

    [Test]
    public void NoPrestigeCap()
    {
        CoopRunLedger _ledger = CreateLedger();
        for (int i = 0; i < 50; i++)
        {
            RerootAndStart(_ledger);
        }

        Assert.AreEqual(50, _ledger.PrestigeCount);
        Assert.Greater(_ledger.RerootCost, (long)int.MaxValue);
        Assert.IsTrue(_ledger.TryReroot(long.MaxValue, out _, out _));
    }

    [Test]
    public void Restore_SetsDisplayValues()
    {
        CoopRunLedger _ledger = CreateLedger();

        _ledger.Restore(CoopRunState.Rerooting, 2, 45);

        Assert.AreEqual(CoopRunState.Rerooting, _ledger.State);
        Assert.AreEqual(400, _ledger.RerootCost);
        Assert.AreEqual(4, _ledger.SeedsPreview);
    }

    [Test]
    public void TryReroot_FinalForest_ReturnsFalse()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.SetFinalForest(true);

        bool _rerooted = _ledger.TryReroot(int.MaxValue, out _, out _);

        Assert.IsFalse(_rerooted);
        Assert.AreEqual(0, _ledger.PrestigeCount);
        Assert.AreEqual(CoopRunState.Playing, _ledger.State);
    }

    [Test]
    public void TryClear_GoalReached_Clears()
    {
        CoopRunLedger _ledger = CreateLedger();

        Assert.IsTrue(_ledger.TryClear(100, 100));
        Assert.AreEqual(CoopRunState.Cleared, _ledger.State);
    }

    [Test]
    public void TryClear_BelowGoal_False()
    {
        CoopRunLedger _ledger = CreateLedger();

        Assert.IsFalse(_ledger.TryClear(99, 100));
        Assert.AreEqual(CoopRunState.Playing, _ledger.State);
    }

    [Test]
    public void TryClear_Twice_SecondFalse()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.TryClear(100, 100);

        Assert.IsFalse(_ledger.TryClear(100, 100));
    }

    [Test]
    public void TryClear_WhileRerooting_ReturnsFalse()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.TryReroot(int.MaxValue, out _, out _);

        Assert.IsFalse(_ledger.TryClear(100, 100));
        Assert.AreEqual(CoopRunState.Rerooting, _ledger.State);
    }

    [Test]
    public void Cleared_TryRerootAndCount_Ignored()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.TryClear(1, 1);

        Fell(_ledger, 3);

        Assert.IsFalse(_ledger.TryReroot(int.MaxValue, out _, out _));
        Assert.AreEqual(0, _ledger.TreesFelled);
        Assert.AreEqual(CoopRunState.Cleared, _ledger.State);
    }

    [Test]
    public void TryPlant_FromCleared_PlantsOnce()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.TryClear(1, 1);

        Assert.IsTrue(_ledger.TryPlant());
        Assert.AreEqual(CoopRunState.Planting, _ledger.State);
        Assert.IsFalse(_ledger.TryPlant());
    }

    [Test]
    public void TryPlant_FromPlaying_False()
    {
        CoopRunLedger _ledger = CreateLedger();

        Assert.IsFalse(_ledger.TryPlant());
        Assert.AreEqual(CoopRunState.Playing, _ledger.State);
    }

    [Test]
    public void TryEnd_FromPlanting_EndsOnce()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.TryClear(1, 1);
        _ledger.TryPlant();

        Assert.IsTrue(_ledger.TryEnd());
        Assert.AreEqual(CoopRunState.Ended, _ledger.State);
        Assert.IsFalse(_ledger.TryEnd());
    }

    [Test]
    public void TryEnd_FromCleared_False()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.TryClear(1, 1);

        Assert.IsFalse(_ledger.TryEnd());
        Assert.AreEqual(CoopRunState.Cleared, _ledger.State);
    }

    [Test]
    public void TryEnd_FromPlaying_False()
    {
        CoopRunLedger _ledger = CreateLedger();

        Assert.IsFalse(_ledger.TryEnd());
        Assert.AreEqual(CoopRunState.Playing, _ledger.State);
    }

    [Test]
    public void TryEnd_CountsWorldTree()
    {
        CoopRunLedger _ledger = CreateLedger();
        Fell(_ledger, 5);
        _ledger.TryClear(5, 5);

        _ledger.TryPlant();
        Assert.AreEqual(5, _ledger.TreesFelled);
        _ledger.TryEnd();

        Assert.AreEqual(6, _ledger.TreesFelled);
    }

    [Test]
    public void Planting_TryRerootAndCount_Ignored()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.TryClear(1, 1);
        _ledger.TryPlant();

        Fell(_ledger, 3);

        Assert.IsFalse(_ledger.TryReroot(int.MaxValue, out _, out _));
        Assert.IsFalse(_ledger.TryStart());
        Assert.AreEqual(0, _ledger.TreesFelled);
        Assert.AreEqual(CoopRunState.Planting, _ledger.State);
    }

    [Test]
    public void Ended_TryRerootAndCount_Ignored()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.TryClear(1, 1);
        _ledger.TryPlant();
        _ledger.TryEnd();

        Fell(_ledger, 3);

        Assert.IsFalse(_ledger.TryReroot(int.MaxValue, out _, out _));
        Assert.AreEqual(1, _ledger.TreesFelled);
        Assert.AreEqual(CoopRunState.Ended, _ledger.State);
    }

    [Test]
    public void Restore_Cleared_StaysCleared()
    {
        CoopRunLedger _ledger = CreateLedger();

        _ledger.Restore(CoopRunState.Cleared, 2, 0);

        Assert.AreEqual(CoopRunState.Cleared, _ledger.State);
        Assert.IsFalse(_ledger.TryStart());
        Assert.IsTrue(_ledger.TryPlant());
    }

    [Test]
    public void Restore_Ended_StaysEnded()
    {
        CoopRunLedger _ledger = CreateLedger();

        _ledger.Restore(CoopRunState.Ended, 5, 0);

        Assert.AreEqual(CoopRunState.Ended, _ledger.State);
        Assert.IsFalse(_ledger.TryClear(100, 100));
        Assert.IsFalse(_ledger.TryPlant());
        Assert.IsFalse(_ledger.TryEnd());
        Assert.IsFalse(_ledger.TryStart());
    }

    [Test]
    public void TryReroot_FinalForestCleared_WorksAgain()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.SetFinalForest(true);
        _ledger.SetFinalForest(false);

        Assert.IsTrue(_ledger.TryReroot(int.MaxValue, out _, out _));
    }

    [Test]
    public void TryReroot_MoneyPastIntMax_Succeeds()
    {
        CoopRunLedger _ledger = CreateLedger();

        Assert.IsTrue(_ledger.TryReroot(5_000_000_000L, out long _cost, out _));
        Assert.AreEqual(100L, _cost);
    }

    [Test]
    public void Rewind_FromEnded_UncountsWorldTree()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.Restore(CoopRunState.Ended, 1, 1_000_000);

        Assert.IsTrue(_ledger.TryRewind(CoopRunState.Cleared));
        Assert.AreEqual(CoopRunState.Cleared, _ledger.State);
        Assert.AreEqual(999_999, _ledger.TreesFelled);
    }

    [Test]
    public void Rewind_FromCleared_KeepsCount()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.Restore(CoopRunState.Cleared, 0, 999_999);

        Assert.IsTrue(_ledger.TryRewind(CoopRunState.Playing));
        Assert.AreEqual(CoopRunState.Playing, _ledger.State);
        Assert.AreEqual(999_999, _ledger.TreesFelled);
    }

    [Test]
    public void Rewind_ReplayCycle_SameCountEachTime()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.Restore(CoopRunState.Cleared, 0, 999_999);

        for (int _i = 0; _i < 3; _i++)
        {
            Assert.IsTrue(_ledger.TryPlant());
            Assert.IsTrue(_ledger.TryEnd());
            Assert.AreEqual(1_000_000, _ledger.TreesFelled);
            Assert.IsTrue(_ledger.TryRewind(CoopRunState.Cleared));
        }

        Assert.AreEqual(999_999, _ledger.TreesFelled);
    }

    [Test]
    public void Rewind_NotFromPlayingOrPlanting()
    {
        CoopRunLedger _playing = CreateLedger();
        CoopRunLedger _planting = CreateLedger();
        _planting.Restore(CoopRunState.Planting, 0, 999_999);

        Assert.IsFalse(_playing.TryRewind(CoopRunState.Cleared));
        Assert.IsFalse(_planting.TryRewind(CoopRunState.Cleared));
        Assert.AreEqual(CoopRunState.Planting, _planting.State);
        Assert.IsTrue(_planting.TryRewind(CoopRunState.Playing));
        Assert.AreEqual(CoopRunState.Playing, _planting.State);
    }
}
