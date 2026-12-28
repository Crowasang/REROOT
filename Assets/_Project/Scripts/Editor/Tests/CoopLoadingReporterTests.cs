using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using R3;
using UnityEngine;

// 협동 씬 준비 알림: 내 플레이어가 생기고 숲이 서버와 맞춰진 뒤 둘레 나무까지 보이면 로딩 화면에 알린다(순서 상관없음).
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

    private sealed class FakeNearTrees : INearTrees
    {
        public UniTaskCompletionSource Shown;
        public int Calls;

        public UniTask WaitShownAsync(CancellationToken _token)
        {
            Calls++;
            return Shown != null ? Shown.Task.AttachExternalCancellation(_token) : UniTask.CompletedTask;
        }
    }

    private FakeNearTrees _nearTrees;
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
        _nearTrees = new FakeNearTrees();
        _reporter = new CoopLoadingReporter(_gate, _localPlayer, _forestSync, _nearTrees, System.Array.Empty<IEffectWarmup>());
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

    [Test]
    public void TreesNotShownYet_StaysVisible_UntilShown()
    {
        _nearTrees.Shown = new UniTaskCompletionSource();
        _forestSync.Value.Value = true;
        Assert.AreEqual(0, _nearTrees.Calls, "플레이어가 생기기 전에는 어디 둘레인지 몰라요");

        SpawnPlayer();
        Assert.IsTrue(_gate.IsVisible.CurrentValue);

        _nearTrees.Shown.TrySetResult();
        Assert.IsFalse(_gate.IsVisible.CurrentValue);
    }

    private sealed class BrokenWarmup : IEffectWarmup
    {
        public int Calls;

        public void Warm(Vector3 _point, Vector3 _forward)
        {
            Calls++;
            throw new System.InvalidOperationException("warm");
        }
    }

    [Test]
    public void BrokenWarmup_DoesNotStopOthers()
    {
        BrokenWarmup _first = new();
        BrokenWarmup _second = new();
        UnityEngine.TestTools.LogAssert.Expect(LogType.Exception, "InvalidOperationException: warm");
        UnityEngine.TestTools.LogAssert.Expect(LogType.Exception, "InvalidOperationException: warm");

        CoopLoadingReporter.WarmAll(new IEffectWarmup[] { _first, _second }, Vector3.zero, Vector3.forward);

        Assert.AreEqual((1, 1), (_first.Calls, _second.Calls));
    }

    private sealed class LongWarmup : IEffectWarmup
    {
        public bool IsEnded;

        public void Warm(Vector3 _point, Vector3 _forward) { }

        public void EndWarm() => IsEnded = true;
    }

    // 오래 떠 있는 연출(세계수 먼지·잎)은 로딩 화면이 열리기 전에 치운다. 하나가 오류를 내도 나머지는 치운다.
    [Test]
    public void EndWarmAll_ClearsLongEffects()
    {
        LongWarmup _long = new();

        CoopLoadingReporter.EndWarmAll(new IEffectWarmup[] { new BrokenWarmup(), _long });

        Assert.IsTrue(_long.IsEnded);
    }

    [Test]
    public void WarmTime_CoversLongestWarmedEffect()
    {
        // 가장 오래 남는 황금 통나무가 사라지고 먼지가 걷힐 때까지 덮어야 들어가자마자 연출이 비치지 않는다.
        GoldenLogSettings _golden = UnityEditor.AssetDatabase.LoadAssetAtPath<GoldenLogSettings>(
            "Assets/_Project/Data/Coop/GoldenLogSettings_01_Default.asset");

        Assert.GreaterOrEqual(CoopLoadingReporter.WARM_SECONDS, _golden.FlySeconds + 0.3f);
    }

    private void SpawnPlayer()
    {
        _playerObject = new GameObject("Player");
        _localPlayer.Value.Value = _playerObject.AddComponent<CoopPlayer>();
    }
}
