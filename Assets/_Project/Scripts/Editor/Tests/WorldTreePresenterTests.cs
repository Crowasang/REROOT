using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// 세계수 보이기: 숲 북쪽 너머에 세우기, 정화 복제본 + 안개 덜 받기, 그림자 끄기, 엔딩 뒤 안개 숨기기.
public class WorldTreePresenterTests
{
    private FakeForest _forest;
    private FakeCoopRun _run;
    private WorldTreeSettings _settings;
    private PurifySettings _purifySettings;
    private PurifyMaterials _materials;
    private Material _treeSource;
    private Material _forestSource;
    private Material _mistMaterial;
    private GameObject _root;
    private WorldTreeView _view;
    private Renderer _modelRenderer;
    private Renderer _mistRenderer;
    private Renderer _beamRenderer;
    private BoxCollider _mistWall;
    private Renderer _markRenderer;
    private WorldTreePresenter _presenter;

    [SetUp]
    public void SetUp()
    {
        _forest = new FakeForest { GridValue = new ForestGrid(10000, 2.5f, 16, 14f, Vector2.zero) };
        _run = new FakeCoopRun();
        _settings = ScriptableObject.CreateInstance<WorldTreeSettings>();
        _purifySettings = PurifyTestSettings.Create(Shader.Find("REROOT/Purify"));
        _materials = new PurifyMaterials(_purifySettings);
        _treeSource = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        _forestSource = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        _mistMaterial = new Material(Shader.Find("REROOT/PurpleMist"));

        _root = new GameObject("WorldTree");
        Transform _model = new GameObject("Model").transform;
        _model.SetParent(_root.transform);
        Transform _mist = new GameObject("Mist").transform;
        _mist.SetParent(_root.transform);
        _modelRenderer = GameObject.CreatePrimitive(PrimitiveType.Cube).GetComponent<Renderer>();
        _modelRenderer.transform.SetParent(_model);
        _modelRenderer.sharedMaterial = _treeSource;
        _mistRenderer = GameObject.CreatePrimitive(PrimitiveType.Sphere).GetComponent<Renderer>();
        _mistRenderer.transform.SetParent(_mist);
        _mistRenderer.sharedMaterial = _mistMaterial;
        Transform _beam = new GameObject("Beam").transform;
        _beam.SetParent(_root.transform);
        _beamRenderer = GameObject.CreatePrimitive(PrimitiveType.Sphere).GetComponent<Renderer>();
        _beamRenderer.transform.SetParent(_beam);
        _beamRenderer.sharedMaterial = _mistMaterial;
        _mistWall = new GameObject("MistWall").AddComponent<BoxCollider>();
        _markRenderer = GameObject.CreatePrimitive(PrimitiveType.Sphere).GetComponent<Renderer>();
        _markRenderer.transform.SetParent(_root.transform);
        _view = _root.AddComponent<WorldTreeView>();
        SerializedObject _serialized = new(_view);
        _serialized.FindProperty("_model").objectReferenceValue = _model;
        _serialized.FindProperty("_mist").objectReferenceValue = _mist;
        _serialized.FindProperty("_beam").objectReferenceValue = _beam;
        _serialized.FindProperty("_mistWall").objectReferenceValue = _mistWall;
        _serialized.FindProperty("_mark").objectReferenceValue = _markRenderer.transform;
        _serialized.ApplyModifiedPropertiesWithoutUndo();

        _presenter = new WorldTreePresenter(_forest, _run, _settings, _purifySettings, _materials, _view);
        _presenter.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _presenter.Dispose();
        _materials.Dispose();
        Object.DestroyImmediate(_root);
        Object.DestroyImmediate(_mistWall.gameObject);
        Object.DestroyImmediate(_treeSource);
        Object.DestroyImmediate(_forestSource);
        Object.DestroyImmediate(_mistMaterial);
        Object.DestroyImmediate(_settings);
        Object.DestroyImmediate(_purifySettings);
    }

    [Test]
    public void Start_PlacesTreeNorthBeyondForest()
    {
        Assert.AreEqual(WorldTreeMath.PositionFor(_forest.Grid.Area, _settings.MistRadius), _view.Position);
    }

    [Test]
    public void Spawned_PlacesTreeAgain()
    {
        _root.transform.position = Vector3.zero;

        _forest.Spawned.OnNext(R3.Unit.Default);

        Assert.AreEqual(WorldTreeMath.PositionFor(_forest.Grid.Area, _settings.MistRadius), _view.Position);
    }

    [Test]
    public void Start_ScalesModelToHeightAndMistToRadius()
    {
        Assert.AreEqual(_settings.Height, _view.ModelRoot.localScale.y, 1e-4f);
        Assert.AreEqual(_settings.MistRadius * 2f, _view.MistRoot.localScale.x, 1e-4f);
    }

    [Test]
    public void Start_ScalesBeamToRadiusAndHeight()
    {
        Vector3 _scale = _view.BeamRoot.localScale;

        Assert.AreEqual(_settings.BeamRadius * 2f, _scale.x, 1e-4f);
        Assert.AreEqual(_settings.BeamHeight * 2f, _scale.y, 1e-4f);
        Assert.AreEqual(_settings.BeamRadius * 2f, _scale.z, 1e-4f);
        Assert.Greater(_settings.BeamHeight, _settings.Height, "빛기둥은 세계수보다 높아야 숲 위로 보인다");
        Assert.Less(_settings.BeamRadius, _settings.MistRadius * 0.2f, "빛기둥은 얇은 기둥이어야 한다");
    }

    [Test]
    public void Start_BeamGetsColorAndFogScale()
    {
        MaterialPropertyBlock _block = new();
        _beamRenderer.GetPropertyBlock(_block);

        Assert.Less(Vector4.Distance(_settings.BeamColor, _block.GetColor("_Color")), 1e-4f);
        Assert.AreEqual(_settings.BeamFogScale, _block.GetFloat("_FogScale"), 1e-5f);
        Assert.AreEqual(_settings.BeamEdgeSoftness, _block.GetFloat("_EdgeSoftness"), 1e-5f);
        Assert.AreEqual(ShadowCastingMode.Off, _beamRenderer.shadowCastingMode);
    }

    [Test]
    public void Cleared_HidesBeam()
    {
        Assert.IsTrue(_beamRenderer.enabled);

        _run.StateValue.Value = CoopRunState.Cleared;

        Assert.IsFalse(_beamRenderer.enabled);
    }

    [Test]
    public void Start_ModelUsesPurifyCloneWithFogScale()
    {
        Material _used = _modelRenderer.sharedMaterial;

        Assert.AreEqual(_purifySettings.Shader, _used.shader);
        Assert.AreEqual(_settings.FogScale, _used.GetFloat("_PurifyFogScale"), 1e-5f);
        Assert.AreEqual("Universal Render Pipeline/Lit", _treeSource.shader.name);
    }

    [Test]
    public void Start_ForestCloneKeepsFogScaleOne()
    {
        Assert.AreEqual(1f, _materials.Get(_forestSource).GetFloat("_PurifyFogScale"), 1e-5f);
    }

    [Test]
    public void Start_TurnsShadowsOff()
    {
        Assert.AreEqual(ShadowCastingMode.Off, _modelRenderer.shadowCastingMode);
        Assert.AreEqual(ShadowCastingMode.Off, _mistRenderer.shadowCastingMode);
    }

    [Test]
    public void Start_MistGetsColorAndFogScale()
    {
        MaterialPropertyBlock _block = new();
        _mistRenderer.GetPropertyBlock(_block);

        Assert.Less(Vector4.Distance(_settings.MistColor, _block.GetColor("_Color")), 1e-4f);
        Assert.AreEqual(_settings.FogScale, _block.GetFloat("_FogScale"), 1e-5f);
    }

    [Test]
    public void Playing_MistWallBlocks()
    {
        Assert.IsTrue(_mistWall.enabled);
    }

    [Test]
    public void Cleared_MistWallOpens()
    {
        _run.StateValue.Value = CoopRunState.Cleared;

        Assert.IsFalse(_mistWall.enabled);
    }

    [Test]
    public void Ended_MistWallOpens()
    {
        _run.StateValue.Value = CoopRunState.Cleared;
        _run.StateValue.Value = CoopRunState.Ended;

        Assert.IsFalse(_mistWall.enabled);
    }

    [Test]
    public void Start_SinksModelIntoGround()
    {
        Assert.AreEqual(-_settings.SinkDepth, _view.ModelRoot.localPosition.y, 1e-4f);
    }

    [Test]
    public void Playing_MarkHidden()
    {
        Assert.IsFalse(_markRenderer.enabled);
    }

    [Test]
    public void Cleared_MarkShown()
    {
        _run.StateValue.Value = CoopRunState.Cleared;

        Assert.IsTrue(_markRenderer.enabled);
    }

    [Test]
    public void Planting_MarkHiddenMistOpen()
    {
        _run.StateValue.Value = CoopRunState.Cleared;
        _run.StateValue.Value = CoopRunState.Planting;

        Assert.IsFalse(_markRenderer.enabled);
        Assert.IsFalse(_mistWall.enabled);
    }

    [Test]
    public void Ended_MarkHidden()
    {
        _run.StateValue.Value = CoopRunState.Cleared;
        _run.StateValue.Value = CoopRunState.Ended;

        Assert.IsFalse(_markRenderer.enabled);
    }

    [Test]
    public void Playing_ModelShown()
    {
        Assert.IsTrue(_view.ModelRoot.gameObject.activeSelf);
    }

    [Test]
    public void Ended_ModelGone()
    {
        _run.StateValue.Value = CoopRunState.Cleared;
        Assert.IsTrue(_view.ModelRoot.gameObject.activeSelf);

        _run.StateValue.Value = CoopRunState.Ended;

        Assert.IsFalse(_view.ModelRoot.gameObject.activeSelf);
    }

    [Test]
    public void BackToCleared_ModelStandsAgain()
    {
        _run.StateValue.Value = CoopRunState.Planting;
        _view.SetFallAngle(30f);
        _view.SetModelVisible(false);
        Assert.AreEqual(30f, Quaternion.Angle(Quaternion.identity, _view.ModelRoot.localRotation), 0.01f);
        Assert.IsFalse(_view.ModelRoot.gameObject.activeSelf);

        _run.StateValue.Value = CoopRunState.Cleared;

        Assert.IsTrue(_view.ModelRoot.gameObject.activeSelf);
        Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, _view.ModelRoot.localRotation), 0.01f);
    }

    // 막 쓰러지는 동안(화면이 어두워지는 동안)은 아직 보여야 한다. 치우는 것은 심기 연출이 까만 화면에서 한다.
    [Test]
    public void Planting_ModelStaysForCinematic()
    {
        _run.StateValue.Value = CoopRunState.Cleared;
        _run.StateValue.Value = CoopRunState.Planting;

        Assert.IsTrue(_view.ModelRoot.gameObject.activeSelf);
    }

    [Test]
    public void Cleared_HidesMist()
    {
        _run.StateValue.Value = CoopRunState.Cleared;

        Assert.IsFalse(_mistRenderer.enabled);
    }

    [Test]
    public void Ended_HidesMist()
    {
        Assert.IsTrue(_mistRenderer.enabled);

        _run.StateValue.Value = CoopRunState.Ended;
        Assert.IsFalse(_mistRenderer.enabled);

        _run.StateValue.Value = CoopRunState.Playing;
        Assert.IsTrue(_mistRenderer.enabled);
    }
}
