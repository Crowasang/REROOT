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
    private Renderer _farMistRenderer;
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
        Transform _farMist = new GameObject("FarMist").transform;
        _farMist.SetParent(_root.transform);
        _farMistRenderer = GameObject.CreatePrimitive(PrimitiveType.Sphere).GetComponent<Renderer>();
        _farMistRenderer.transform.SetParent(_farMist);
        _farMistRenderer.sharedMaterial = _mistMaterial;
        _mistWall = new GameObject("MistWall").AddComponent<BoxCollider>();
        _markRenderer = GameObject.CreatePrimitive(PrimitiveType.Sphere).GetComponent<Renderer>();
        _markRenderer.transform.SetParent(_root.transform);
        _view = _root.AddComponent<WorldTreeView>();
        SerializedObject _serialized = new(_view);
        _serialized.FindProperty("_model").objectReferenceValue = _model;
        _serialized.FindProperty("_mist").objectReferenceValue = _mist;
        _serialized.FindProperty("_farMist").objectReferenceValue = _farMist;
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
    public void Start_ScalesFarMistToRadiusAndHeight()
    {
        Vector3 _scale = _view.FarMistRoot.localScale;

        Assert.AreEqual(_settings.FarMistRadius * 2f, _scale.x, 1e-4f);
        Assert.AreEqual(_settings.FarMistHeight * 2f, _scale.y, 1e-4f);
        Assert.AreEqual(_settings.FarMistRadius * 2f, _scale.z, 1e-4f);
        Assert.Greater(_settings.FarMistHeight, _settings.Height, "먼 안개 기둥은 세계수보다 높아야 숲 위로 보인다");
    }

    [Test]
    public void Start_FarMistGetsFarColorAndFogScale()
    {
        MaterialPropertyBlock _block = new();
        _farMistRenderer.GetPropertyBlock(_block);

        Assert.Less(Vector4.Distance(_settings.FarMistColor, _block.GetColor("_Color")), 1e-4f);
        Assert.AreEqual(_settings.FarMistFogScale, _block.GetFloat("_FogScale"), 1e-5f);
        Assert.AreEqual(_settings.FarMistEdgeSoftness, _block.GetFloat("_EdgeSoftness"), 1e-5f);
        Assert.AreEqual(ShadowCastingMode.Off, _farMistRenderer.shadowCastingMode);
    }

    [Test]
    public void Cleared_HidesFarMist()
    {
        Assert.IsTrue(_farMistRenderer.enabled);

        _run.StateValue.Value = CoopRunState.Cleared;

        Assert.IsFalse(_farMistRenderer.enabled);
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
