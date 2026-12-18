using NUnit.Framework;

// 협동 판 규칙: 벤 나무 수, 다 벴음 → 심기 → 엔딩, 개발용 되돌리기. 환생(REROOT)은 없다(유물 나무로 바뀜).
public class CoopRunLedgerTests
{
    private static CoopRunLedger CreateLedger()
    {
        return new CoopRunLedger();
    }

    private static void Fell(CoopRunLedger _ledger, int _count)
    {
        for (int i = 0; i < _count; i++)
        {
            _ledger.CountFelled();
        }
    }


    [Test]
    public void Restore_OldRerootingSave_IsPlaying()
    {
        CoopRunLedger _ledger = CreateLedger();

        // 환생이 있던 옛 세이브(REROOT 화면 중)는 베는 중으로 이어간다.
        _ledger.Restore(CoopRunState.Rerooting, 45);

        Assert.AreEqual(CoopRunState.Playing, _ledger.State);
        Assert.AreEqual(45, _ledger.TreesFelled);
    }

    [TestCase(CoopRunState.Cleared)]
    [TestCase(CoopRunState.Ended)]
    public void Restore_KeepsClearedAndEnded(CoopRunState _state)
    {
        CoopRunLedger _ledger = CreateLedger();

        _ledger.Restore(_state, 3);

        Assert.AreEqual(_state, _ledger.State);
    }

    [TestCase(CoopRunState.Cleared)]
    [TestCase(CoopRunState.Planting)]
    [TestCase(CoopRunState.Ended)]
    public void NotPlaying_CountFelled_Ignored(CoopRunState _state)
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.Restore(_state, 7);

        _ledger.CountFelled();

        Assert.AreEqual(7, _ledger.TreesFelled);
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
    public void Rewind_FromEnded_UncountsWorldTree()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.Restore(CoopRunState.Ended, 1_000_000);

        Assert.IsTrue(_ledger.TryRewind(CoopRunState.Cleared));
        Assert.AreEqual(CoopRunState.Cleared, _ledger.State);
        Assert.AreEqual(999_999, _ledger.TreesFelled);
    }

    [Test]
    public void Rewind_FromCleared_KeepsCount()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.Restore(CoopRunState.Cleared, 999_999);

        Assert.IsTrue(_ledger.TryRewind(CoopRunState.Playing));
        Assert.AreEqual(CoopRunState.Playing, _ledger.State);
        Assert.AreEqual(999_999, _ledger.TreesFelled);
    }

    [Test]
    public void Rewind_ReplayCycle_SameCountEachTime()
    {
        CoopRunLedger _ledger = CreateLedger();
        _ledger.Restore(CoopRunState.Cleared, 999_999);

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
        _planting.Restore(CoopRunState.Planting, 999_999);

        Assert.IsFalse(_playing.TryRewind(CoopRunState.Cleared));
        Assert.IsFalse(_planting.TryRewind(CoopRunState.Cleared));
        Assert.AreEqual(CoopRunState.Planting, _planting.State);
        Assert.IsTrue(_planting.TryRewind(CoopRunState.Playing));
        Assert.AreEqual(CoopRunState.Playing, _planting.State);
    }
}
