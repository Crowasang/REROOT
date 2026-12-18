using System.Collections.Generic;
using NUnit.Framework;

// 호스트 세이브: Root에 남는 협동 세계 기록. 세션 중에는 협동 씬이 준 최신 값을 저장하고, 없으면 마지막 값을 저장한다.
public class CoopWorldStoreTests
{
    private static CoopWorldData World(int _money, int _prestige)
    {
        return new CoopWorldData
        {
            Money = _money,
            Seeds = 3,
            PrestigeCount = _prestige,
            TreesFelled = 7,
            UpgradeLevels = new Dictionary<string, int> { { "a", 2 } },
        };
    }

    [Test]
    public void Load_CopiesWorldFromSaveData()
    {
        CoopWorldStore _store = new();
        _store.Load(new SaveData { CoopWorld = World(50, 2) });

        Assert.AreEqual(50, _store.Snapshot.Money);
        Assert.AreEqual(2, _store.Snapshot.PrestigeCount);
        Assert.AreEqual(2, _store.Snapshot.UpgradeLevels["a"]);
    }

    [Test]
    public void Load_NullWorld_StartsEmpty()
    {
        CoopWorldStore _store = new();
        _store.Load(new SaveData { CoopWorld = null });

        Assert.AreEqual(0, _store.Snapshot.Money);
        Assert.IsNotNull(_store.Snapshot.UpgradeLevels);
    }

    [Test]
    public void Write_WithoutSource_WritesStoredWorld()
    {
        CoopWorldStore _store = new();
        _store.Load(new SaveData { CoopWorld = World(50, 2) });
        SaveData _data = new();

        _store.Write(_data);

        Assert.AreEqual(50, _data.CoopWorld.Money);
    }

    // 게임을 끄면 접속이 먼저 닫혀 저장할 때는 값을 못 받는다. 닫히기 직전에 받아 둔 값이 저장돼야 한다.
    [Test]
    public void PullLatest_ThenSourceGone_WriteKeepsPulledValue()
    {
        CoopWorldData _current = World(120, 0);
        CoopWorldStore _store = new();
        _store.SetSource(() => _current);

        _store.PullLatest();
        _current = null;
        SaveData _data = new();
        _store.Write(_data);

        Assert.AreEqual(120, _data.CoopWorld.Money);
        Assert.IsTrue(_store.HasProgress);
    }

    [Test]
    public void Write_WithSource_PullsLatest()
    {
        CoopWorldStore _store = new();
        _store.Load(new SaveData { CoopWorld = World(50, 2) });
        _store.SetSource(() => World(120, 3));
        SaveData _data = new();

        _store.Write(_data);

        Assert.AreEqual(120, _data.CoopWorld.Money);
        Assert.AreEqual(120, _store.Snapshot.Money);
    }

    [Test]
    public void Write_SourceReturnsNull_KeepsLastWorld()
    {
        CoopWorldStore _store = new();
        _store.SetSource(() => World(120, 3));
        _store.Write(new SaveData());
        _store.SetSource(() => null);
        SaveData _data = new();

        _store.Write(_data);

        Assert.AreEqual(120, _data.CoopWorld.Money);
    }

    [Test]
    public void ClearSource_StopsPulling()
    {
        CoopWorldStore _store = new();
        _store.Load(new SaveData { CoopWorld = World(50, 2) });
        _store.SetSource(() => World(999, 9));
        _store.ClearSource();
        SaveData _data = new();

        _store.Write(_data);

        Assert.AreEqual(50, _data.CoopWorld.Money);
    }

    [Test]
    public void Snapshot_IsCopy()
    {
        CoopWorldStore _store = new();
        _store.Load(new SaveData { CoopWorld = World(50, 2) });

        CoopWorldData _copy = _store.Snapshot;
        _copy.Money = 1;
        _copy.UpgradeLevels["a"] = 9;

        Assert.AreEqual(50, _store.Snapshot.Money);
        Assert.AreEqual(2, _store.Snapshot.UpgradeLevels["a"]);
    }

    [Test]
    public void ResetWorld_ClearsWorldAndProgress()
    {
        CoopWorldStore _store = new();
        _store.Load(new SaveData { CoopWorld = World(50, 2) });

        _store.ResetWorld();

        Assert.IsFalse(_store.HasProgress);
        Assert.AreEqual(0, _store.Snapshot.Money);
        Assert.AreEqual(0, _store.Snapshot.UpgradeLevels.Count);
    }

    [Test]
    public void ResetWorld_ThenWrite_SavesEmptyWorldEvenWithSource()
    {
        CoopWorldStore _store = new();
        _store.Load(new SaveData { CoopWorld = World(50, 2) });
        _store.SetSource(() => World(99, 3));

        _store.ResetWorld();
        SaveData _data = new();
        _store.Write(_data);

        Assert.AreEqual(0, _data.CoopWorld.Money);
        Assert.AreEqual(0, _data.CoopWorld.PrestigeCount);
    }
}
