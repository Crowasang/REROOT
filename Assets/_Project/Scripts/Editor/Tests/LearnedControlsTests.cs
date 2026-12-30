using NUnit.Framework;

// 조작 안내는 처음 한 번만: 익힌 기록이 세이브를 거쳐도 남고, New Game이면 다시 비운다.
public class LearnedControlsTests
{
    [Test]
    public void Fresh_NothingLearned()
    {
        LearnedControls _controls = new();
        _controls.Load(new SaveData());

        Assert.IsFalse(_controls.HasMoved.CurrentValue);
        Assert.IsFalse(_controls.HasSwung.CurrentValue);
        Assert.IsFalse(_controls.HasOpenedMap.CurrentValue);
    }

    [Test]
    public void SaveAndLoad_KeepsOpenedMap()
    {
        LearnedControls _before = new();
        _before.MarkMapOpened();
        SaveData _data = new();
        _before.Write(_data);

        LearnedControls _after = new();
        _after.Load(_data);

        Assert.IsTrue(_after.HasOpenedMap.CurrentValue);
    }

    // 지도 안내는 처음 한 번만: 열어 보지 않고 꺼도 이어하기에서 다시 뜨지 않는다.
    [Test]
    public void SaveAndLoad_KeepsSeenMapHint()
    {
        LearnedControls _before = new();
        Assert.IsFalse(_before.HasSeenMapHint);
        _before.MarkMapHintSeen();
        SaveData _data = new();
        _before.Write(_data);

        LearnedControls _after = new();
        _after.Load(_data);

        Assert.IsTrue(_after.HasSeenMapHint);
        Assert.IsFalse(_after.HasOpenedMap.CurrentValue);
    }

    [Test]
    public void SaveAndLoad_KeepsEachLearned()
    {
        LearnedControls _before = new();
        _before.MarkMoved();
        SaveData _data = new();
        _before.Write(_data);

        LearnedControls _after = new();
        _after.Load(_data);

        Assert.IsTrue(_after.HasMoved.CurrentValue);
        Assert.IsFalse(_after.HasSwung.CurrentValue);
    }

    [Test]
    public void Reset_ClearsAll()
    {
        LearnedControls _controls = new();
        _controls.MarkMoved();
        _controls.MarkSwung();
        _controls.MarkMapOpened();
        _controls.MarkMapHintSeen();
        _controls.Reset();

        Assert.IsFalse(_controls.HasMoved.CurrentValue);
        Assert.IsFalse(_controls.HasSwung.CurrentValue);
        Assert.IsFalse(_controls.HasOpenedMap.CurrentValue);
        Assert.IsFalse(_controls.HasSeenMapHint);
    }
}
