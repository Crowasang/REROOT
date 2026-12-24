using NUnit.Framework;

// 숲 상태: 쓰러진 나무는 비트 하나, 맞았지만 서 있는 나무만 남은 체력을 따로 든다.
public class ForestStateTests
{
    [Test]
    public void ApplyDamage_ReducesHp_ThenFells()
    {
        var _state = new ForestState(1_000);

        Assert.IsFalse(_state.ApplyDamage(7, 4, 10));
        Assert.AreEqual(6, _state.GetHp(7, 10));
        Assert.AreEqual(6, _state.Damaged[7]);

        Assert.IsTrue(_state.ApplyDamage(7, 6, 10));
        Assert.IsTrue(_state.IsFelled(7));
        Assert.AreEqual(1, _state.FelledCount);
        Assert.AreEqual(0, _state.GetHp(7, 10));
        Assert.IsFalse(_state.Damaged.ContainsKey(7));
    }

    [Test]
    public void ApplyDamage_ZeroDamage_LeavesTreeUntouched()
    {
        var _state = new ForestState(100);

        Assert.IsFalse(_state.ApplyDamage(5, 0, 10));
        Assert.IsFalse(_state.Damaged.ContainsKey(5));
        Assert.AreEqual(10, _state.GetHp(5, 10));
    }

    [Test]
    public void ApplyDamage_AlreadyFelled_Ignored()
    {
        var _state = new ForestState(100);
        Assert.IsTrue(_state.ApplyDamage(3, 99, 10));

        Assert.IsFalse(_state.ApplyDamage(3, 5, 10));
        Assert.AreEqual(1, _state.FelledCount);
        Assert.IsFalse(_state.Damaged.ContainsKey(3));
    }

    [Test]
    public void FelledBits_RoundTrip_RecountsFelled()
    {
        var _state = new ForestState(100);
        _state.ApplyDamage(0, 10, 10);
        _state.ApplyDamage(63, 10, 10);
        _state.ApplyDamage(99, 10, 10);

        var _copy = new ForestState(100);
        _copy.SetFelledBits(_state.GetFelledBits());

        Assert.AreEqual(3, _copy.FelledCount);
        Assert.IsTrue(_copy.IsFelled(63));
        Assert.IsFalse(_copy.IsFelled(64));
    }

    [Test]
    public void Clear_ResetsEverything()
    {
        var _state = new ForestState(100);
        _state.ApplyDamage(1, 10, 10);
        _state.ApplyDamage(2, 3, 10);

        _state.Clear();

        Assert.AreEqual(0, _state.FelledCount);
        Assert.IsFalse(_state.IsFelled(1));
        Assert.AreEqual(0, _state.Damaged.Count);
    }

    // 쓰러진 자리를 여덟씩 건너뛰는 데 쓴다. 바이트 경계에 안 맞는 묶음도 맞아야 한다.
    [Test]
    public void NextNotFelled_SkipsFelledSlots([Values(0, 3, 8)] int _first, [Values(1, 5, 16, 21)] int _count)
    {
        var _state = new ForestState(64);
        int _end = _first + _count;
        for (int i = _first; i < _end; i++)
        {
            Assert.AreEqual(i, _state.NextNotFelled(_first, _end));
            _state.ApplyDamage(i, 1, 1);
        }

        Assert.AreEqual(_end, _state.NextNotFelled(_first, _end));
    }
}
