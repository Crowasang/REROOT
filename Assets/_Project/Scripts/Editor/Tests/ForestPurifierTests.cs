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
    private static readonly Color CLEAN_SKY = new(0.45f, 0.62f, 0.85f);
    private static readonly Color CLEAN_GROUND = new(0.33f, 0.38f, 0.3f);
    private const float CLEAN_EXPOSURE = 1.15f;
    private const float CLEAN_THICKNESS = 0.85f;

    private Color _savedFog;
    private Material _savedSky;
    private Material _cleanSky;

    [SetUp]
    public void SetUp()
    {
        _savedFog = RenderSettings.fogColor;
        RenderSettings.fogColor = CLEAN_FOG;
        _savedSky = RenderSettings.skybox;
        _cleanSky = new Material(Shader.Find("Skybox/Procedural"));
        _cleanSky.SetColor("_SkyTint", CLEAN_SKY);
        _cleanSky.SetColor("_GroundColor", CLEAN_GROUND);
        _cleanSky.SetFloat("_Exposure", CLEAN_EXPOSURE);
        _cleanSky.SetFloat("_AtmosphereThickness", CLEAN_THICKNESS);
        RenderSettings.skybox = _cleanSky;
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
        RenderSettings.skybox = _savedSky;
        Object.DestroyImmediate(_cleanSky);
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
    public void Ring_SetsRadiusAndClearsFogWithIt()
    {
        _run.StateValue.Value = CoopRunState.Planting;
        _purifier.SetRing(300f, 0.5f);

        Assert.AreEqual(300f, Global("_PurifyRingRadius"), 1e-3f);
        // 지금 안개(4분의 1 걷힘)에서 맑은 안개까지 물결 진행만큼 더 걷힌다
        Color _expected = Color.Lerp(_settings.CorruptFogColor, CLEAN_FOG, Mathf.Lerp(0.25f, 1f, 0.5f));
        Assert.Less(Vector4.Distance(_expected, RenderSettings.fogColor), 1e-4f);
    }

    [Test]
    public void Ring_Full_FogClean()
    {
        _purifier.SetRing(1000f, 1f);

        Assert.Less(Vector4.Distance(CLEAN_FOG, RenderSettings.fogColor), 1e-4f);
    }

    [Test]
    public void Ring_Reset_BackToPlaying()
    {
        _purifier.SetRing(300f, 0.5f);
        _purifier.SetRing(0f, 0f);

        Assert.AreEqual(0f, Global("_PurifyRingRadius"), 1e-5f);
        Color _expected = Color.Lerp(_settings.CorruptFogColor, CLEAN_FOG, 0.25f);
        Assert.Less(Vector4.Distance(_expected, RenderSettings.fogColor), 1e-4f);
    }

    [Test]
    public void Ring_BeforeStart_KeepsCleanFogForStart()
    {
        Color _before = RenderSettings.fogColor;
        ForestPurifier _late = new(_forest, _run, _settings, _materials, null);
        _late.SetRing(500f, 1f);
        Assert.Less(Vector4.Distance(_before, RenderSettings.fogColor), 1e-4f, "시작 전에는 안개를 건드리지 않는다");
        _late.Dispose();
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

    // 하늘도 안개와 같은 정도로 탁한 보라 → 맑은 하늘. 하늘 재질 에셋은 그대로 두고 복제본만 바꾼다.
    [Test]
    public void Start_SkyUsesCloneAndKeepsOriginal()
    {
        Assert.AreNotSame(_cleanSky, RenderSettings.skybox);
        Assert.Less(Vector4.Distance(CLEAN_SKY, _cleanSky.GetColor("_SkyTint")), 1e-4f);
    }

    [Test]
    public void Playing_SkyBetweenCorruptAndClean()
    {
        Material _sky = RenderSettings.skybox;

        Assert.Less(Vector4.Distance(Color.Lerp(_settings.CorruptSkyTint, CLEAN_SKY, 0.25f), _sky.GetColor("_SkyTint")), 1e-4f);
        Assert.Less(Vector4.Distance(Color.Lerp(_settings.CorruptSkyGround, CLEAN_GROUND, 0.25f), _sky.GetColor("_GroundColor")), 1e-4f);
        Assert.AreEqual(Mathf.Lerp(_settings.CorruptSkyExposure, CLEAN_EXPOSURE, 0.25f), _sky.GetFloat("_Exposure"), 1e-4f);
        Assert.AreEqual(Mathf.Lerp(_settings.CorruptSkyThickness, CLEAN_THICKNESS, 0.25f), _sky.GetFloat("_AtmosphereThickness"), 1e-4f);
    }

    [Test]
    public void Ended_SkyIsClean()
    {
        _run.StateValue.Value = CoopRunState.Ended;

        Assert.Less(Vector4.Distance(CLEAN_SKY, RenderSettings.skybox.GetColor("_SkyTint")), 1e-4f);
        Assert.AreEqual(CLEAN_EXPOSURE, RenderSettings.skybox.GetFloat("_Exposure"), 1e-4f);
    }

    [Test]
    public void Dispose_RestoresOriginalSky()
    {
        _purifier.Dispose();

        Assert.AreSame(_cleanSky, RenderSettings.skybox);
    }
}
