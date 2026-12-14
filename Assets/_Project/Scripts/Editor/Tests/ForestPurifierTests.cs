using NUnit.Framework;
using UnityEngine;

// 정화 값 갱신: 벤 비율 → 정화 정도, 새 숲은 0부터, 엔딩 뒤는 완전히 정화, 안개색.
public class ForestPurifierTests
{
    private static readonly Color CLEAN_FOG = new(0.6f, 0.7f, 0.8f);

    private FakeForest _forest;
    private FakeCoopRun _run;
    private PurifySettings _settings;
    private PurifyMaterials _materials;
    private ForestPurifier _purifier;
    private Color _savedFog;

    [SetUp]
    public void SetUp()
    {
        _savedFog = RenderSettings.fogColor;
        RenderSettings.fogColor = CLEAN_FOG;
        _forest = new FakeForest { TreeCountValue = 1000, FelledCountValue = 500 };
        _run = new FakeCoopRun();
        _settings = PurifyTestSettings.Create(Shader.Find("REROOT/Purify"));
        _materials = new PurifyMaterials(_settings);
        _purifier = new ForestPurifier(_forest, _run, _settings, _materials, null);
        _purifier.Start();
    }

    [TearDown]
    public void TearDown()
    {
        _purifier.Dispose();
        _materials.Dispose();
        Object.DestroyImmediate(_settings);
        RenderSettings.fogColor = _savedFog;
    }

    private static float Global(string _name) => Shader.GetGlobalFloat(_name);

    [Test]
    public void Start_PurityFromFelledShare() => Assert.AreEqual(0.175f, Global("_PurifyPurity"), 1e-5f);

    [Test]
    public void Felled_RefreshesPurity()
    {
        _forest.FelledCountValue = 1000;
        _forest.Felled.OnNext(default);

        Assert.AreEqual(0.35f, Global("_PurifyPurity"), 1e-5f);
    }

    [Test]
    public void Spawned_NewForest_ResetsPurity()
    {
        _forest.FelledCountValue = 0;
        _forest.Spawned.OnNext(R3.Unit.Default);

        Assert.AreEqual(0f, Global("_PurifyPurity"), 1e-5f);
    }

    [Test]
    public void Ended_FullRingAndCleanFog()
    {
        _run.StateValue.Value = CoopRunState.Ended;

        Assert.AreEqual(PurifyMath.FULL_RING, Global("_PurifyRingRadius"), 1e-3f);
        Assert.Less(Vector4.Distance(CLEAN_FOG, RenderSettings.fogColor), 1e-4f);
    }

    [Test]
    public void Playing_NoRing_FogBetweenCorruptAndClean()
    {
        Assert.AreEqual(0f, Global("_PurifyRingRadius"), 1e-5f);
        // 절반 벰 → 안개는 4분의 1만 걷힌다(다 베어도 절반)
        Color _expected = Color.Lerp(_settings.CorruptFogColor, CLEAN_FOG, 0.25f);
        Assert.Less(Vector4.Distance(_expected, RenderSettings.fogColor), 1e-4f);
    }

    [Test]
    public void Start_FloorGetsFloorStrength()
    {
        GameObject _floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        Material _source = new(Shader.Find("Universal Render Pipeline/Lit"));
        _floor.GetComponent<Renderer>().sharedMaterial = _source;
        ForestPurifier _withFloor = new(_forest, _run, _settings, _materials, _floor.GetComponent<Renderer>());
        try
        {
            _withFloor.Start();

            Material _floorMaterial = _floor.GetComponent<Renderer>().sharedMaterial;
            Assert.AreEqual(_settings.FloorStrength, _floorMaterial.GetFloat("_PurifyStrength"), 1e-5f);
            Assert.Greater(_settings.FloorStrength, 1f);
        }
        finally
        {
            _withFloor.Dispose();
            Object.DestroyImmediate(_floor);
            Object.DestroyImmediate(_source);
        }
    }

    [Test]
    public void Dispose_RestoresCleanFog()
    {
        _purifier.Dispose();

        Assert.Less(Vector4.Distance(CLEAN_FOG, RenderSettings.fogColor), 1e-4f);
    }
}
