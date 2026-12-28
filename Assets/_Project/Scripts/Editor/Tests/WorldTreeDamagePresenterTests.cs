using NUnit.Framework;
using R3;
using UnityEditor;
using UnityEngine;

// 세계수를 칠 때: 맞은 비율만큼 금이 뻗고, 절반이 넘으면 잎이 떨어지며 삐걱거린다.
public class WorldTreeDamagePresenterTests
{
    private sealed class FakeHits : IWorldTreeHits
    {
        public readonly ReactiveProperty<float> RatioValue = new(0f);
        public readonly Subject<WorldTreeHit> Hits = new();
        public ReadOnlyReactiveProperty<float> Ratio => RatioValue;
        public Observable<WorldTreeHit> OnHit => Hits;
    }

    private static readonly Vector3 POINT = new(3f, 1f, 1340f);

    private FakeHits _hits;
    private FakeWorldTreeEffects _effects;
    private FakeAudioService _audio;
    private WorldTreeSettings _settings;
    private GameObject _root;
    private WorldTreeView _view;
    private WorldTreeDamagePresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _hits = new FakeHits();
        _effects = new FakeWorldTreeEffects();
        _audio = new FakeAudioService();
        _settings = ScriptableObject.CreateInstance<WorldTreeSettings>();
        SerializedObject _serialized = new(_settings);
        // 뻗는 시간 0 = 바로(DOTween은 테스트에서 돌지 않는다)
        _serialized.FindProperty("_crackSeconds").floatValue = 0f;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        _root = new GameObject("WorldTree");
        _view = _root.AddComponent<WorldTreeView>();
        _presenter = new WorldTreeDamagePresenter(_hits, _settings, _view, _effects, _audio);
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        Object.DestroyImmediate(_root);
        Object.DestroyImmediate(_settings);
    }

    [Test]
    public void Ratio_DrivesCrack()
    {
        _presenter.Start();

        _hits.RatioValue.Value = 0.4f;
        Assert.AreEqual(0.4f, _view.Crack, 1e-4f);

        _hits.RatioValue.Value = 0f;
        Assert.AreEqual(0f, _view.Crack, 1e-4f);
    }

    [Test]
    public void LateJoiner_SeesCurrentCrackAtOnce()
    {
        _hits.RatioValue.Value = 0.7f;

        _presenter.Start();

        Assert.AreEqual(0.7f, _view.Crack, 1e-4f);
    }

    [Test]
    public void EarlyHit_NoLeavesNoCreak()
    {
        _presenter.Start();

        _hits.Hits.OnNext(new WorldTreeHit(POINT, _settings.CreakFrom - 0.1f, false));

        Assert.IsEmpty(_effects.Leaves);
        Assert.IsEmpty(_audio.PlayedAt);
    }

    [Test]
    public void HitPastHalf_DropsLeavesAndCreaks()
    {
        _presenter.Start();

        _hits.Hits.OnNext(new WorldTreeHit(POINT, _settings.CreakFrom, false));

        CollectionAssert.AreEqual(new[] { POINT }, _effects.Leaves);
        CollectionAssert.AreEqual(new[] { (SoundId.WorldTreeCreak, POINT) }, _audio.PlayedAt);
    }

    // 마지막 한 방 뒤에는 소리가 멎고 금만 밝아진다.
    [Test]
    public void FellingHit_StaysQuiet()
    {
        _presenter.Start();

        _hits.Hits.OnNext(new WorldTreeHit(POINT, 1f, true));

        Assert.IsEmpty(_effects.Leaves);
        Assert.IsEmpty(_audio.PlayedAt);
    }
}
