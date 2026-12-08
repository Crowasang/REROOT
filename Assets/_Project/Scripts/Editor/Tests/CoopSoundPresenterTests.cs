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

    private sealed class FakeForest : IForest
    {
        public readonly Subject<Trees> Hits = new();

        public int RemainingCount => 0;
        public Observable<Trees> OnTreeHit => Hits;
        public Observable<Trees> OnTreeFelled => Observable.Empty<Trees>();
        public Observable<Unit> OnCleared => Observable.Empty<Unit>();
        public int SpawnedCount => 0;

        public void Spawn(StageData _stage) { }

        public void Spawn(StageData _stage, int _seed) { }

        public int IndexOf(Trees _tree) => -1;

        public Trees GetAt(int _index) => null;

        public void SetHealthWithoutEffects(int _index, int _health) { }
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

        public void CloseWindow(bool _relock) { }

        public void CloseMenu() => MenuOpen.Value = false;
    }

    private sealed class FakeLocalPlayer : ILocalPlayer
    {
        public readonly ReactiveProperty<CoopPlayer> Value = new(null);
        public ReadOnlyReactiveProperty<CoopPlayer> Player => Value;
    }

    private sealed class FakeGrindZone : IGrindZone
    {
        public readonly ReactiveProperty<int> Stored = new(0);
        public ReadOnlyReactiveProperty<bool> IsLocalPlayerInRange { get; } = new ReactiveProperty<bool>(false);
        public ReadOnlyReactiveProperty<int> StoredView => Stored;
        public Vector3 DropPoint => new(1f, 2f, 3f);
        public int ServerFreeSpace => int.MaxValue;

        public int ServerAdd(int _amount) => _amount;

        public void ServerClear() { }
    }

    private sealed class TestTree : Trees
    {
    }

    private FakeAudio _audio;
    private FakeForest _forest;
    private FakeTeamUpgrades _upgrades;
    private FakeCursor _cursor;
    private FakeGrindZone _grinder;
    private CoopSoundPresenter _presenter;
    private GameObject _treeObject;
    private FakeLocalPlayer _localPlayer;
    private GameObject _playerObject;

    [SetUp]
    public void SetUp()
    {
        _audio = new FakeAudio();
        _forest = new FakeForest();
        _upgrades = new FakeTeamUpgrades();
        _cursor = new FakeCursor();
        _grinder = new FakeGrindZone();
        _localPlayer = new FakeLocalPlayer();
        _presenter = new CoopSoundPresenter(_audio, _forest, _upgrades, _cursor, _localPlayer, _grinder);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        if (_treeObject != null)
        {
            Object.DestroyImmediate(_treeObject);
        }

        if (_playerObject != null)
        {
            Object.DestroyImmediate(_playerObject);
        }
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

    [Test]
    public void MenuOpen_DucksMusic()
    {
        _cursor.MenuOpen.Value = true;
        Assert.IsTrue(_audio.IsDucked);

        _cursor.MenuOpen.Value = false;
        Assert.IsFalse(_audio.IsDucked);
    }

    [Test]
    public void TreeHit_StandingTree_PlaysChopAtTree()
    {
        Trees _tree = NewTree(new Vector3(5f, 0f, 7f), 3);

        _forest.Hits.OnNext(_tree);

        Assert.AreEqual(1, _audio.PlayedAt.Count);
        Assert.AreEqual(SoundId.Chop, _audio.PlayedAt[0].Id);
        Assert.AreEqual(new Vector3(5f, 0f, 7f), _audio.PlayedAt[0].Position);
    }

    [Test]
    public void TreeHit_FelledTree_PlaysChopAndTreeFall()
    {
        Trees _tree = NewTree(new Vector3(1f, 0f, 1f), 0);

        _forest.Hits.OnNext(_tree);

        CollectionAssert.AreEqual(new[] { SoundId.Chop, SoundId.TreeFall }, _audio.PlayedAt.ConvertAll(_call => _call.Id));
    }

    [Test]
    public void GrinderStoredUp_PlaysFeedAtDropPoint()
    {
        _grinder.Stored.Value = 5;
        _grinder.Stored.Value = 0;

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

    private Trees NewTree(Vector3 _position, int _hp)
    {
        _treeObject = new GameObject("Tree");
        _treeObject.transform.position = _position;
        TestTree _tree = _treeObject.AddComponent<TestTree>();
        SerializedObject _serialized = new(_tree);
        _serialized.FindProperty("_currentHp").intValue = _hp;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _tree;
    }
}
