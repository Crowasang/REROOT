using System.Collections.Generic;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

// 숲 저장: 쓰러짐 비트(압축 + Base64)와 맞은 나무 체력을 호스트 세이브에 담고, 배치 버전이 다르면 숲만 새로 깐다.
public class ForestSaveDataTests
{
    private readonly List<Object> _created = new();

    [TearDown]
    public void TearDown()
    {
        foreach (Object _object in _created)
        {
            Object.DestroyImmediate(_object);
        }

        _created.Clear();
    }

    [Test]
    public void ForestSave_RoundTrip()
    {
        Forest _source = TestForests.Create(10, _created, out StageData _stage, 123);
        List<int> _near = TestForests.StandingNear(_source);
        _source.Hit(_near[0], 10, false);
        _source.Hit(_near[1], 4, false);

        string _json = JsonConvert.SerializeObject(ForestSaveData.From(_source, 1));
        ForestSaveData _loaded = JsonConvert.DeserializeObject<ForestSaveData>(_json);

        Forest _target = TestForests.Create(10, _created, out _, 5);
        Assert.IsTrue(_loaded.TryRestore(_target, _stage, 1));

        Assert.AreEqual(123, _target.Seed);
        Assert.IsFalse(_target.IsStanding(_near[0]));
        Assert.AreEqual(6, _target.State.GetHp(_near[1], 10));
        Assert.AreEqual(1, _target.FelledCount);
    }

    // 압축은 나중에 다른 스레드가 하므로, 그사이 더 벤 나무가 끼어들면 안 된다.
    [Test]
    public void ForestSave_KeepsMomentItWasMade()
    {
        Forest _source = TestForests.Create(10, _created, out StageData _stage, 123);
        List<int> _near = TestForests.StandingNear(_source);
        _source.Hit(_near[0], 10, false);
        ForestSaveData _saved = ForestSaveData.From(_source, 1).Clone();

        _source.Hit(_near[1], 10, false);
        _source.Hit(_near[2], 4, false);
        Forest _target = TestForests.Create(10, _created, out _, 5);
        Assert.IsTrue(_saved.TryRestore(_target, _stage, 1));

        Assert.AreEqual(1, _target.FelledCount);
        Assert.IsFalse(_target.IsStanding(_near[0]));
        Assert.AreEqual(0, _saved.Damaged.Count);
    }

    [Test]
    public void ForestSave_VersionMismatch_StartsFresh()
    {
        Forest _source = TestForests.Create(10, _created, out StageData _stage, 123);
        ForestSaveData _saved = ForestSaveData.From(_source, 1);
        Forest _target = TestForests.Create(10, _created, out _, 5);

        Assert.IsFalse(_saved.TryRestore(_target, _stage, 2));
        Assert.AreEqual(5, _target.Seed);
        Assert.IsFalse(new ForestSaveData().TryRestore(_target, _stage, 1));
    }

    [Test]
    public void CoopWorldData_Clone_CopiesForest()
    {
        var _world = new CoopWorldData
        {
            Forest = new ForestSaveData { Seed = 9, LayoutVersion = 1, FelledBits = "AA==", Damaged = new Dictionary<int, int> { { 1, 2 } } },
        };

        CoopWorldData _copy = _world.Clone();
        _copy.Forest.Damaged[1] = 7;

        Assert.AreEqual(9, _copy.Forest.Seed);
        Assert.AreEqual("AA==", _copy.Forest.FelledBits);
        Assert.AreEqual(2, _world.Forest.Damaged[1]);
    }
}
