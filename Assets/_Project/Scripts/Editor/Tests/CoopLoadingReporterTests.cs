using NUnit.Framework;
using R3;
using UnityEngine;

// 협동 씬 준비 알림: 내 플레이어가 생기고 숲이 서버와 맞춰지면 로딩 화면에 알린다(순서 상관없음).
public class CoopLoadingReporterTests
{
    private sealed class FakeLocalPlayer : ILocalPlayer
    {
        public readonly ReactiveProperty<CoopPlayer> Value = new(null);
        public ReadOnlyReactiveProperty<CoopPlayer> Player => Value;
    }

    private sealed class FakeForestSync : IForestSync
    {
        public readonly ReactiveProperty<bool> Value = new(false);
        public ReadOnlyReactiveProperty<bool> IsSynced => Value;
    }

    private LoadingGate _gate;
    private FakeLocalPlayer _localPlayer;
    private FakeForestSync _forestSync;
    private CoopLoadingReporter _reporter;
    private GameObject _playerObject;

    [SetUp]
    public void SetUp()
    {
        _gate = new LoadingGate();
        _gate.Begin();
        _localPlayer = new FakeLocalPlayer();
        _forestSync = new FakeForestSync();
        _reporter = new CoopLoadingReporter(_gate, _localPlayer, _forestSync);
        _reporter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _reporter.Dispose();
        _gate.Dispose();
        if (_playerObject != null)
        {
            Object.DestroyImmediate(_playerObject);
        }
    }

    [Test]
    public void NothingReady_StaysVisible()
    {
        Assert.IsTrue(_gate.IsVisible.CurrentValue);
    }

    [Test]
    public void PlayerThenForest_Hides()
    {
        SpawnPlayer();
        Assert.IsTrue(_gate.IsVisible.CurrentValue);

        _forestSync.Value.Value = true;
        Assert.IsFalse(_gate.IsVisible.CurrentValue);
    }

    [Test]
    public void ForestThenPlayer_Hides()
    {
        _forestSync.Value.Value = true;
        Assert.IsTrue(_gate.IsVisible.CurrentValue);

        SpawnPlayer();
        Assert.IsFalse(_gate.IsVisible.CurrentValue);
    }

    private void SpawnPlayer()
    {
        _playerObject = new GameObject("Player");
        _localPlayer.Value.Value = _playerObject.AddComponent<CoopPlayer>();
    }
}
