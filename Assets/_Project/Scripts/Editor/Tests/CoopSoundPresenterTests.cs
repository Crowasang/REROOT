using System.Collections.Generic;
using NUnit.Framework;
using R3;
using UnityEditor;
using UnityEngine;

// 협동 소리: 숲 배경음, 나무 찍기·쓰러짐(나무 위치 3D), 분쇄기 투입(투입구 위치 3D), 강화 구매.
public class CoopSoundPresenterTests
{
    private sealed class FakeAudio : IAudioService
    {
        public readonly List<SoundId> Played = new();
        public readonly List<(SoundId Id, Vector3 Position)> PlayedAt = new();
        public MusicId? Music;
        public bool IsDucked;

        public void PlaySfx(SoundId _id) => Played.Add(_id);

        public void PlaySfxAt(SoundId _id, Vector3 _position) => PlayedAt.Add((_id, _position));

        public void PlayMusic(MusicId _id) => Music = _id;

        public void StopMusic() => Music = null;

        public void SetMusicDucked(bool _isDucked) => IsDucked = _isDucked;

        public void SetSfxVolume(float _volume) { }

        public void SetMusicVolume(float _volume) { }
    }

    private sealed class FakeTeamUpgrades : ITeamUpgrades
    {
        public readonly Subject<UpgradePurchaseResult> Results = new();
        public Observable<UpgradePurchaseResult> OnPurchaseResult => Results;

        public void RequestPurchase(UpgradeData _upgrade) { }
    }

    private sealed class FakeCursor : ICoopCursor
    {
        public readonly ReactiveProperty<bool> MenuOpen = new(false);
        public ReadOnlyReactiveProperty<bool> IsLocked { get; } = new ReactiveProperty<bool>(true);
        public ReadOnlyReactiveProperty<bool> IsMenuOpen => MenuOpen;

        public void OpenWindow() { }

        public void OpenFixedWindow() { }

        public Observable<Unit> OnBlockedEscape => Observable.Empty<Unit>();
        public void SetMenuBlocked(bool _isBlocked) { }
        public readonly ReactiveProperty<bool> WindowsBlocked = new(false);
        public ReadOnlyReactiveProperty<bool> AreWindowsBlocked => WindowsBlocked;
        public void SetWindowsBlocked(bool _isBlocked) => WindowsBlocked.Value = _isBlocked;
        public void CloseWindow(bool _relock) { }

        public void CloseMenu() => MenuOpen.Value = false;
    }

    private sealed class FakeLocalPlayer : ILocalPlayer
    {
        public readonly ReactiveProperty<CoopPlayer> Value = new(null);
        public ReadOnlyReactiveProperty<CoopPlayer> Player => Value;
    }

    private sealed class FakeCreditsRoll : ICreditsRoll
    {
        public readonly ReactiveProperty<bool> Value = new(false);
        public ReadOnlyReactiveProperty<bool> IsRolling => Value;
    }

    private sealed class FakeGiantAxe : IGiantAxeImpacts
    {
        public readonly Subject<GiantAxeLane> Impact = new();
        public Observable<GiantAxeLane> OnImpact => Impact;
    }

    private sealed class FakeCleansingWave : ICleansingWaveCasts
    {
        public readonly Subject<Vector3> Cast = new();
        public Observable<Vector3> OnCast => Cast;
    }

    private sealed class FakeGrindZone : IGrindZone
    {
        public readonly ReactiveProperty<int> Stored = new(0);
        public readonly ReactiveProperty<long> Fed = new(0);
        public ReadOnlyReactiveProperty<bool> IsLocalPlayerInRange { get; } = new ReactiveProperty<bool>(false);
        public ReadOnlyReactiveProperty<int> StoredView => Stored;
        public ReadOnlyReactiveProperty<long> FedTotalView => Fed;
        public Vector3 DropPoint => new(1f, 2f, 3f);
        public int ServerFreeSpace => int.MaxValue;
        public int? ServerSavedStored => null;

        public int ServerAdd(int _amount) => _amount;
        public void ServerFeed(Unity.Netcode.NetworkObject _source, int _amount) { }

        public void ServerClear() { }
    }

    private sealed class FakeGoldenLogs : IGoldenLogs
    {
        public readonly Subject<GoldenLogHit> Hits = new();
        public Observable<GoldenLogHit> OnGoldenLog => Hits;
    }

    private sealed class FakeRollingLogs : IRollingLogs
    {
        public readonly Subject<GiantAxeLane> Rolls = new();
        public Observable<GiantAxeLane> OnRoll => Rolls;
    }

    private FakeAudio _audio;
    private readonly List<Object> _created = new();
    private Forest _forest;
    private FakeTeamUpgrades _upgrades;
    private FakeCursor _cursor;
    private FakeGrindZone _grinder;
    private FakeCreditsRoll _credits;
    private FakeGiantAxe _giantAxe;
    private FakeCleansingWave _cleansingWave;
    private FakeGoldenLogs _goldenLogs;
    private FakeRollingLogs _rollingLogs;
    private CoopSoundPresenter _presenter;
    private FakeLocalPlayer _localPlayer;
    private GameObject _playerObject;

    [SetUp]
    public void SetUp()
    {
        _audio = new FakeAudio();
        _forest = TestForests.Create(10, _created, out _);
        _upgrades = new FakeTeamUpgrades();
        _cursor = new FakeCursor();
        _grinder = new FakeGrindZone();
        _credits = new FakeCreditsRoll();
        _giantAxe = new FakeGiantAxe();
        _cleansingWave = new FakeCleansingWave();
        _goldenLogs = new FakeGoldenLogs();
        _rollingLogs = new FakeRollingLogs();
        _localPlayer = new FakeLocalPlayer();
        _presenter = new CoopSoundPresenter(_audio, _forest, _upgrades, _cursor, _localPlayer, _grinder, _credits, _giantAxe, _cleansingWave, _goldenLogs, _rollingLogs);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        _forest.Dispose();
        foreach (Object _object in _created)
        {
            Object.DestroyImmediate(_object);
        }

        _created.Clear();

        if (_playerObject != null)
        {
            Object.DestroyImmediate(_playerObject);
        }
    }

    [Test]
    public void GoldenLog_PlaysRewardSound()
    {
        _goldenLogs.Hits.OnNext(new GoldenLogHit(Vector3.zero, 100));
        Assert.Contains(SoundId.Reward, _audio.Played);
    }

    [Test]
    public void Start_WithoutLocalPlayer_PlaysNoMusic()
    {
        // 에디터에서 협동 씬을 바로 실행하면 접속 없이 열렸다가 메인 화면으로 넘어간다. 그동안 숲 배경음이 먼저 나오면 안 된다.
        Assert.IsNull(_audio.Music);
    }

    [Test]
    public void LocalPlayerSpawned_PlaysForestMusic()
    {
        _playerObject = new GameObject("Player");
        _localPlayer.Value.Value = _playerObject.AddComponent<CoopPlayer>();

        Assert.AreEqual(MusicId.Forest, _audio.Music);
    }

    // 크레딧 도중에 들어온 사람도 크레딧 곡을 듣는다(내 플레이어는 크레딧보다 늦게 생긴다).
    [Test]
    public void LocalPlayerSpawned_DuringCredits_KeepsCreditsMusic()
    {
        _credits.Value.Value = true;
        _playerObject = new GameObject("Player");
        _localPlayer.Value.Value = _playerObject.AddComponent<CoopPlayer>();

        Assert.AreEqual(MusicId.Credits, _audio.Music);
    }

    [Test]
    public void CreditsRolling_PlaysCreditsMusic_ThenForestAfter()
    {
        _credits.Value.Value = true;
        Assert.AreEqual(MusicId.Credits, _audio.Music);

        _credits.Value.Value = false;
        Assert.AreEqual(MusicId.Forest, _audio.Music);
    }

    [Test]
    public void MenuOpen_DucksMusic()
    {
        _cursor.MenuOpen.Value = true;
        Assert.IsTrue(_audio.IsDucked);

        _cursor.MenuOpen.Value = false;
        Assert.IsFalse(_audio.IsDucked);
    }

    [Test]
    public void RollingLog_PlaysWhereItStarts()
    {
        GiantAxeLane.TryCreate(new Vector3(5f, 0f, 0f), Vector3.forward, 20f, 4f, out GiantAxeLane _lane);

        _rollingLogs.Rolls.OnNext(_lane);

        Assert.AreEqual(1, _audio.PlayedAt.Count);
        Assert.AreEqual(SoundId.RollingLog, _audio.PlayedAt[0].Id);
        Assert.AreEqual(_lane.Origin, _audio.PlayedAt[0].Position);
    }

    [Test]
    public void GiantAxeImpact_PlaysSlamInFrontOfCaster()
    {
        GiantAxeLane.TryCreate(new Vector3(5f, 0f, 0f), Vector3.forward, 20f, 4f, out GiantAxeLane _lane);

        _giantAxe.Impact.OnNext(_lane);

        Assert.AreEqual(1, _audio.PlayedAt.Count);
        Assert.AreEqual(SoundId.GiantAxe, _audio.PlayedAt[0].Id);
        Assert.AreEqual(_lane.Origin, _audio.PlayedAt[0].Position);
    }

    [Test]
    public void CleansingWave_PlaysWaveAtCenter()
    {
        Vector3 _center = new(3f, 0f, 4f);

        _cleansingWave.Cast.OnNext(_center);

        Assert.AreEqual(1, _audio.PlayedAt.Count);
        Assert.AreEqual(SoundId.CleansingWave, _audio.PlayedAt[0].Id);
        Assert.AreEqual(_center, _audio.PlayedAt[0].Position);
    }

    [Test]
    public void TreeHit_StandingTree_PlaysChopAtTree()
    {
        int _target = TestForests.StandingNear(_forest)[0];

        ForestHit _hit = _forest.Hit(_target, 3, false);

        Assert.AreEqual(1, _audio.PlayedAt.Count);
        Assert.AreEqual(SoundId.Chop, _audio.PlayedAt[0].Id);
        Assert.AreEqual(_hit.Position, _audio.PlayedAt[0].Position);
    }

    [Test]
    public void TreeHit_FelledTree_PlaysChopAndTreeFall()
    {
        int _target = TestForests.StandingNear(_forest)[0];

        ForestHit _hit = _forest.Hit(_target, 10, false);

        Assert.IsTrue(_hit.IsFelled);
        CollectionAssert.AreEqual(new[] { SoundId.Chop, SoundId.TreeFall }, _audio.PlayedAt.ConvertAll(_call => _call.Id));
        Assert.AreEqual(_hit.Position, _audio.PlayedAt[1].Position);
    }

    [Test]
    public void FedTotalUp_PlaysFeedAtDropPoint_EvenIfStoredNeverRises()
    {
        // 갈기가 넣기보다 빨라 안에 든 양은 0 그대로여도 넣은 총량이 늘면 소리가 나야 한다.
        _grinder.Fed.Value = 5;
        _grinder.Fed.Value = 5;
        _grinder.Stored.Value = 3;

        Assert.AreEqual(1, _audio.PlayedAt.Count);
        Assert.AreEqual(SoundId.Feed, _audio.PlayedAt[0].Id);
        Assert.AreEqual(_grinder.DropPoint, _audio.PlayedAt[0].Position);
    }

    [Test]
    public void PurchaseSuccess_PlaysUpgradeBuy_FailureDoesNot()
    {
        _upgrades.Results.OnNext(new UpgradePurchaseResult(null, false));
        _upgrades.Results.OnNext(new UpgradePurchaseResult(null, true));

        CollectionAssert.AreEqual(new[] { SoundId.UpgradeBuy }, _audio.Played);
    }
}
