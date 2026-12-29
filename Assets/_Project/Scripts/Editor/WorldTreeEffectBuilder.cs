using UnityEditor;
using UnityEngine;

// 세계수 파티클 프리팹(떨어지는 잎, 큰 먼지)을 만들고 WorldTreeSettings에 텍스처·프리팹을 연결한다. 모양 숫자를 바꾸면 다시 실행한다.
public static class WorldTreeEffectBuilder
{
    private const string SETTINGS = "Assets/_Project/Data/Coop/WorldTreeSettings_01_Default.asset";
    private const string EFFECT_DIR = "Assets/_Project/Prefabs/Coop/Effects/";
    private const string SHADER_DIR = "Assets/_Project/Art/Shaders/";

    [MenuItem("REROOT/Coop/Build World Tree Effects")]
    public static void Build()
    {
        SerializedObject _settings = new(AssetDatabase.LoadAssetAtPath<WorldTreeSettings>(SETTINGS));
        _settings.FindProperty("_barkMap").objectReferenceValue = ImportMap("Tex_WorldTreeBark.png", TextureWrapMode.Repeat, 8);
        _settings.FindProperty("_crackMap").objectReferenceValue = ImportMap("Tex_WorldTreeCrack.png", TextureWrapMode.Clamp, 4);
        _settings.FindProperty("_leafPrefab").objectReferenceValue = BuildLeaves();
        _settings.FindProperty("_dustPrefab").objectReferenceValue = BuildDust();
        _settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    // 색이 아니라 숫자(높이·거리)를 담은 그림이라 sRGB를 끄고, 거리 값이 뭉개지지 않게 BC7로 줄인다.
    private static Texture2D ImportMap(string _name, TextureWrapMode _vertical, int _aniso)
    {
        TextureImporter _importer = (TextureImporter)AssetImporter.GetAtPath(SHADER_DIR + _name);
        _importer.sRGBTexture = false;
        _importer.wrapModeU = TextureWrapMode.Repeat;
        _importer.wrapModeV = _vertical;
        _importer.anisoLevel = _aniso;
        _importer.mipmapEnabled = true;
        _importer.maxTextureSize = 2048;
        _importer.textureCompression = TextureImporterCompression.CompressedHQ;
        _importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(SHADER_DIR + _name);
    }

    private static ParticleSystem BuildLeaves()
    {
        GameObject _object = new("Fx_WorldTreeLeaves");
        ParticleSystem _system = Prepare(_object, 48, "Mat_TreeFx_Leaf.mat");
        ParticleSystem.MainModule _main = _system.main;
        _main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6.5f);
        _main.startSpeed = 0f;
        _main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.6f);
        _main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        _main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.42f, 0.62f, 0.3f), new Color(0.72f, 0.66f, 0.3f));

        ParticleSystem.ShapeModule _shape = _system.shape;
        _shape.enabled = true;
        _shape.shapeType = ParticleSystemShapeType.Box;
        _shape.scale = new Vector3(15f, 8f, 15f);

        SetVelocity(_system, new Vector2(-0.6f, 0.6f), new Vector2(-3.2f, -1.8f), new Vector2(-0.6f, 0.6f));
        // 바람에 흔들리며 내려온다.
        ParticleSystem.NoiseModule _noise = _system.noise;
        _noise.enabled = true;
        _noise.strength = 1.1f;
        _noise.frequency = 0.35f;
        ParticleSystem.RotationOverLifetimeModule _rotation = _system.rotationOverLifetime;
        _rotation.enabled = true;
        _rotation.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
        FadeAlpha(_system, 1f, 0.05f, 0.8f);
        return Save(_object);
    }

    private static ParticleSystem BuildDust()
    {
        GameObject _object = new("Fx_WorldTreeDust");
        ParticleSystem _system = Prepare(_object, 14, "Mat_TreeFx_Soft.mat");
        ParticleSystem.MainModule _main = _system.main;
        _main.startLifetime = new ParticleSystem.MinMaxCurve(2.8f, 4.6f);
        _main.startSpeed = new ParticleSystem.MinMaxCurve(14f, 55f);
        _main.startSize = new ParticleSystem.MinMaxCurve(38f, 78f);
        _main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        _main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.6f, 0.53f, 0.43f), new Color(0.76f, 0.7f, 0.58f));

        // 땅을 따라 옆으로 퍼지며 조금 떠오른다.
        ParticleSystem.ShapeModule _shape = _system.shape;
        _shape.enabled = true;
        _shape.shapeType = ParticleSystemShapeType.Circle;
        _shape.radius = 18f;
        _shape.rotation = new Vector3(90f, 0f, 0f);
        SetVelocity(_system, Vector2.zero, new Vector2(2f, 9f), Vector2.zero);
        ParticleSystem.LimitVelocityOverLifetimeModule _limit = _system.limitVelocityOverLifetime;
        _limit.enabled = true;
        _limit.limit = 4f;
        _limit.dampen = 0.06f;
        ParticleSystem.SizeOverLifetimeModule _size = _system.sizeOverLifetime;
        _size.enabled = true;
        _size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f, 0f, 5f), new Keyframe(1f, 1.5f, 0.3f, 0f)));
        ParticleSystem.RotationOverLifetimeModule _rotation = _system.rotationOverLifetime;
        _rotation.enabled = true;
        _rotation.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
        FadeAlpha(_system, 0.85f, 0.05f, 0.5f);
        return Save(_object);
    }

    // 한 번에 _count개를 뿌리는 파티클(ParticleBurst가 첫 Burst 수를 읽는다).
    private static ParticleSystem Prepare(GameObject _object, int _count, string _material)
    {
        ParticleSystem _system = _object.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule _main = _system.main;
        _main.loop = false;
        _main.playOnAwake = false;
        _main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystem.EmissionModule _emission = _system.emission;
        _emission.rateOverTime = 0f;
        _emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)_count) });
        ParticleSystemRenderer _renderer = _object.GetComponent<ParticleSystemRenderer>();
        _renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(EFFECT_DIR + _material);
        _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _renderer.receiveShadows = false;
        // 카메라 바로 앞의 큰 먼지도 화면을 꽉 채울 수 있게
        _renderer.maxParticleSize = 3f;
        return _system;
    }

    private static void SetVelocity(ParticleSystem _system, Vector2 _x, Vector2 _y, Vector2 _z)
    {
        ParticleSystem.VelocityOverLifetimeModule _velocity = _system.velocityOverLifetime;
        _velocity.enabled = true;
        _velocity.space = ParticleSystemSimulationSpace.World;
        _velocity.x = new ParticleSystem.MinMaxCurve(_x.x, _x.y);
        _velocity.y = new ParticleSystem.MinMaxCurve(_y.x, _y.y);
        _velocity.z = new ParticleSystem.MinMaxCurve(_z.x, _z.y);
    }

    private static void FadeAlpha(ParticleSystem _system, float _alpha, float _in, float _out)
    {
        Gradient _gradient = new();
        _gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(_alpha, _in), new GradientAlphaKey(_alpha, _out), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule _color = _system.colorOverLifetime;
        _color.enabled = true;
        _color.color = _gradient;
    }

    private static ParticleSystem Save(GameObject _object)
    {
        GameObject _prefab = PrefabUtility.SaveAsPrefabAsset(_object, $"{EFFECT_DIR}{_object.name}.prefab");
        Object.DestroyImmediate(_object);
        return _prefab.GetComponent<ParticleSystem>();
    }
}
