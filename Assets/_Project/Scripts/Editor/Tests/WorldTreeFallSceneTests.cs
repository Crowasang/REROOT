using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 세계수가 쓰러지는 장면: 소리가 멎고 → 우지끈하며 기울고 → 땅에 부딪혀 먼지와 큰 소리(한 번씩만).
public class WorldTreeFallSceneTests
{
    private static readonly Vector3 PLANTER = new(0f, 0f, -60f);

    private FakeAudioService _audio;
    private FakeWorldTreeEffects _effects;
    private WorldTreeSettings _settings;
    private EndingSettings _ending;
    private GameObject _root;
    private Transform _model;
    private Camera _camera;
    private WorldTreeFallScene _scene;

    [SetUp]
    public void SetUp()
    {
        _audio = new FakeAudioService { Music = MusicId.Forest };
        _effects = new FakeWorldTreeEffects();
        _settings = ScriptableObject.CreateInstance<WorldTreeSettings>();
        _ending = ScriptableObject.CreateInstance<EndingSettings>();
        _root = new GameObject("WorldTree");
        _model = new GameObject("Model").transform;
        _model.SetParent(_root.transform);
        WorldTreeView _view = _root.AddComponent<WorldTreeView>();
        SerializedObject _tree = new(_view);
        _tree.FindProperty("_model").objectReferenceValue = _model;
        _tree.ApplyModifiedPropertiesWithoutUndo();
        _camera = new GameObject("Camera").AddComponent<Camera>();
        _camera.transform.SetParent(_root.transform);
        _camera.fieldOfView = 50f;
        EndingCinematicView _cinematic = _root.AddComponent<EndingCinematicView>();
        SerializedObject _serialized = new(_cinematic);
        _serialized.FindProperty("_camera").objectReferenceValue = _camera;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        _scene = new WorldTreeFallScene(_view, _settings, _ending, _cinematic, _effects, _audio, new SettingsService());
        _scene.Begin();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_root);
        Object.DestroyImmediate(_settings);
        Object.DestroyImmediate(_ending);
    }

    [Test]
    public void Glow_MusicStops_TreeStands()
    {
        _scene.Tick(EndingPhase.Glow, 0.5f, PLANTER);

        Assert.IsNull(_audio.Music);
        Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, _model.localRotation), 0.01f);
    }

    [Test]
    public void Topple_PlaysFallSoundOnce_TreeLeansAwayFromPlanter()
    {
        _scene.Tick(EndingPhase.Topple, 0f, PLANTER);
        _scene.Tick(EndingPhase.Topple, 1f, PLANTER);

        CollectionAssert.AreEqual(new[] { SoundId.WorldTreeFall }, _audio.Played);
        Assert.AreEqual(1, _effects.BaseDust);
        Assert.AreEqual(_settings.FallDegrees, Quaternion.Angle(Quaternion.identity, _model.localRotation), 0.05f);
        Vector3 _top = _model.localRotation * Vector3.up;
        Assert.AreEqual(0f, _top.z, 1e-3f, "친 사람 쪽으로도 반대쪽으로도 아니고 화면 옆으로");
        Assert.AreEqual(_settings.CameraFov, _camera.fieldOfView, 1e-3f);
    }

    // 쓰러지는 도중에 사람이 움직이거나 나가도 쓰러지는 쪽은 바뀌지 않는다.
    [Test]
    public void Topple_DirectionStaysFixed()
    {
        _scene.Tick(EndingPhase.Topple, 0.5f, PLANTER);
        Quaternion _before = _model.localRotation;

        _scene.Tick(EndingPhase.Topple, 0.5f, null);

        Assert.AreEqual(0f, Quaternion.Angle(_before, _model.localRotation), 0.01f);
    }

    [Test]
    public void Impact_BoomAndDustOnce()
    {
        _scene.Tick(EndingPhase.Topple, 1f, PLANTER);
        _scene.Tick(EndingPhase.Impact, 0f, PLANTER);
        _scene.Tick(EndingPhase.Impact, 0.5f, PLANTER);

        Assert.AreEqual(1, _audio.Played.Count(_id => _id == SoundId.WorldTreeImpact));
        Assert.AreEqual(1, _effects.ImpactDust);
    }

    // 까만 화면이 되면 세계수를 치우고, 카메라 화각과 숲 음악을 되돌린다.
    [Test]
    public void Black_HidesTree_RestoresCameraAndMusic()
    {
        _scene.Tick(EndingPhase.Glow, 1f, PLANTER);
        _scene.Tick(EndingPhase.Topple, 1f, PLANTER);

        _scene.Tick(EndingPhase.Black, 0f, PLANTER);

        Assert.IsFalse(_model.gameObject.activeSelf);
        Assert.AreEqual(50f, _camera.fieldOfView, 1e-3f);
        Assert.AreEqual(MusicId.Forest, _audio.Music);
    }

    // 크레딧 때 들어온 사람: 쓰러지는 소리도 없고 크레딧 음악을 건드리지 않는다.
    [Test]
    public void ArriveAfterBlack_NoSound_MusicUntouched()
    {
        _audio.Music = MusicId.Credits;

        _scene.Tick(EndingPhase.Credits, 0.2f, PLANTER);

        Assert.IsEmpty(_audio.Played);
        Assert.AreEqual(MusicId.Credits, _audio.Music);
        Assert.IsFalse(_model.gameObject.activeSelf);
    }

    // 쓰러지는 도중에 방을 나가면 메인 화면 음악 위에 숲 음악을 다시 틀지 않는다.
    [Test]
    public void Stop_Leaving_DoesNotRestartForestMusic()
    {
        _scene.Tick(EndingPhase.Glow, 1f, PLANTER);

        _scene.Stop(true);

        Assert.IsNull(_audio.Music);
    }

    [Test]
    public void Stop_MidFall_RestoresMusicAndCamera()
    {
        _scene.Tick(EndingPhase.Glow, 1f, PLANTER);
        _scene.Tick(EndingPhase.Topple, 0.5f, PLANTER);

        _scene.Stop();

        Assert.AreEqual(MusicId.Forest, _audio.Music);
        Assert.AreEqual(50f, _camera.fieldOfView, 1e-3f);
    }
}
