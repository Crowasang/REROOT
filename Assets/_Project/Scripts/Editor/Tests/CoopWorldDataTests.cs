using System.Collections.Generic;
using NUnit.Framework;

// 협동 세계 기록 ↔ 팀 지갑·강화(기존 ISaveable Load/Write를 그대로 쓴다)
public class CoopWorldDataTests
{
    [Test]
    public void ToSaveData_LoadsIntoWallet()
    {
        CoopWorldData _world = new() { Money = 40, Seeds = 6 };
        Wallet _wallet = new();

        _wallet.Load(_world.ToSaveData());

        Assert.AreEqual(40, _wallet.Wood.CurrentValue);
        Assert.AreEqual(6, _wallet.Seeds.CurrentValue);
        _wallet.Dispose();
    }

    [Test]
    public void ToSaveData_CopiesUpgradeLevels()
    {
        CoopWorldData _world = new() { UpgradeLevels = new Dictionary<string, int> { { "a", 2 } } };

        SaveData _data = _world.ToSaveData();
        _data.UpgradeLevels["a"] = 9;

        Assert.AreEqual(2, _world.UpgradeLevels["a"]);
    }

    [Test]
    public void From_CapturesWalletAndRun()
    {
        Wallet _wallet = new();
        _wallet.AddWood(25);
        _wallet.AddSeeds(4);
        SaveData _team = new() { UpgradeLevels = new Dictionary<string, int> { { "b", 1 } } };
        _wallet.Write(_team);

        CoopWorldData _world = CoopWorldData.From(_team, 11);

        Assert.AreEqual(25, _world.Money);
        Assert.AreEqual(4, _world.Seeds);
        Assert.AreEqual(1, _world.UpgradeLevels["b"]);
        Assert.AreEqual(11, _world.TreesFelled);
        // 환생은 없어져서 새로 쓰지 않는다(옛 세이브는 읽기만).
        Assert.AreEqual(0, _world.PrestigeCount);
        Assert.IsFalse(_world.IsRerooting);
        _wallet.Dispose();
    }

    [Test]
    public void Clone_DeepCopiesLevels()
    {
        CoopWorldData _world = new() { Money = 5, UpgradeLevels = new Dictionary<string, int> { { "a", 1 } } };

        CoopWorldData _copy = _world.Clone();
        _copy.UpgradeLevels["a"] = 3;

        Assert.AreEqual(5, _copy.Money);
        Assert.AreEqual(1, _world.UpgradeLevels["a"]);
    }

    [Test]
    public void Clone_CopiesPlaySecondsAndEnding()
    {
        CoopWorldData _world = new() { PlaySeconds = 4321.5, HasSeenEnding = true };

        CoopWorldData _copy = _world.Clone();

        Assert.AreEqual(4321.5, _copy.PlaySeconds, 1e-9);
        Assert.IsTrue(_copy.HasSeenEnding);
    }

    [Test]
    public void Clone_CopiesTutorial()
    {
        CoopWorldData _world = new() { TutorialStep = 2, TutorialProgress = 7 };

        CoopWorldData _copy = _world.Clone();

        Assert.AreEqual(2, _copy.TutorialStep);
        Assert.AreEqual(7, _copy.TutorialProgress);
    }

    [Test]
    public void Clone_CopiesIsCleared()
    {
        CoopWorldData _world = new() { IsCleared = true };

        Assert.IsTrue(_world.Clone().IsCleared);
    }

    [Test]
    public void From_NegativeValues_ClampedToZero()
    {
        CoopWorldData _world = CoopWorldData.From(new SaveData { Wood = -5, Seeds = -1 }, -3);

        Assert.AreEqual(0, _world.Money);
        Assert.AreEqual(0, _world.Seeds);
        Assert.AreEqual(0, _world.TreesFelled);
    }

    // 숲이 새로 깔리면(세이브에 숲 없음·배치 버전 다름) 벤 수도 0부터: 벤 수 = 쓰러진 나무 수
    [Test]
    public void RestoredTreesFelled_NoForest_Zero()
    {
        CoopWorldData _world = new() { TreesFelled = 50 };

        Assert.AreEqual(0, _world.RestoredTreesFelled(1));
    }

    [Test]
    public void RestoredTreesFelled_LayoutVersionDiffers_Zero()
    {
        CoopWorldData _world = new() { TreesFelled = 50, Forest = new ForestSaveData { LayoutVersion = 1, FelledBits = "AA==" } };

        Assert.AreEqual(0, _world.RestoredTreesFelled(2));
    }

    [Test]
    public void RestoredTreesFelled_SameLayout_Kept()
    {
        CoopWorldData _world = new() { TreesFelled = 50, Forest = new ForestSaveData { LayoutVersion = 1, FelledBits = "AA==" } };

        Assert.AreEqual(50, _world.RestoredTreesFelled(1));
    }

    // 배치 버전이 바뀌어 숲이 새로 깔리면 다 벤 상태(안개 열림)도 이어받지 않는다.
    [Test]
    public void RestoredCleared_OnlyWithSameForest()
    {
        CoopWorldData _world = new() { IsCleared = true, Forest = new ForestSaveData { LayoutVersion = 1, FelledBits = "AA==" } };

        Assert.IsTrue(_world.RestoredCleared(1));
        Assert.IsFalse(_world.RestoredCleared(2));
    }

    [Test]
    public void ToSaveData_MoneyPastIntMax_LoadsIntoWallet()
    {
        CoopWorldData _world = new() { Money = 3_000_000_000L };
        Wallet _wallet = new();

        _wallet.Load(_world.ToSaveData());

        Assert.AreEqual(3_000_000_000L, _wallet.Wood.CurrentValue);
        _wallet.Dispose();
    }

    [Test]
    public void HasProgress_FreshWorld_False()
    {
        Assert.IsFalse(new CoopWorldData().HasProgress);
    }

    [Test]
    public void HasProgress_UpgradeAtLevelZeroOnly_False()
    {
        CoopWorldData _world = new() { UpgradeLevels = new Dictionary<string, int> { { "a", 0 } } };

        Assert.IsFalse(_world.HasProgress);
    }

    [Test]
    public void HasProgress_AnyProgress_True()
    {
        Assert.IsTrue(new CoopWorldData { Money = 1 }.HasProgress);
        Assert.IsTrue(new CoopWorldData { UpgradeLevels = new Dictionary<string, int> { { "a", 1 } } }.HasProgress);
        Assert.IsTrue(new CoopWorldData { Forest = new ForestSaveData() }.HasProgress);
        Assert.IsTrue(new CoopWorldData { PlaySeconds = 5 }.HasProgress);
        Assert.IsTrue(new CoopWorldData { HasSeenEnding = true }.HasProgress);
    }

    [Test]
    public void Clone_CopiesGrinderWood()
    {
        CoopWorldData _world = new() { GrinderWood = 1234 };

        Assert.AreEqual(1234, _world.Clone().GrinderWood);
    }
}
