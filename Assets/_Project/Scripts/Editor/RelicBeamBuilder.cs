using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// 메뉴 REROOT/Coop/Build Relic Beam: 유물 나무 빛기둥 재질(Mat_05_RelicBeam, 더하기·안개 없음)과 프리팹(RelicBeam)을 만들고,
// CoopScene이 열려 있으면 CoopLifetimeScope에 연결한다. 다시 돌리면 새로 만든다. 색은 RelicSettings.GlowColor를 쓴다.
public static class RelicBeamBuilder
{
    private const string SCENE_NAME = "CoopScene";
    private const string SHADER_NAME = "REROOT/RelicBeam";
    private const string MATERIAL_PATH = "Assets/_Project/Art/Materials/Mat_05_RelicBeam.mat";
    private const string PREFAB_PATH = "Assets/_Project/Prefabs/Coop/RelicBeam.prefab";
    private const string SETTINGS_PATH = "Assets/_Project/Data/Coop/RelicSettings_01_Default.asset";
    private static readonly int COLOR_ID = Shader.PropertyToID("_Color");
    // 빛기둥 굵기(지름, m)
    private const float BEAM_WIDTH = 1.4f;

    [MenuItem("REROOT/Coop/Build Relic Beam")]
    public static void Build()
    {
        Shader _shader = Shader.Find(SHADER_NAME);
        RelicSettings _settings = AssetDatabase.LoadAssetAtPath<RelicSettings>(SETTINGS_PATH);
        if (_shader == null || _settings == null)
        {
            Debug.LogError($"[유물 빛기둥] 셰이더({SHADER_NAME}) 또는 설정({SETTINGS_PATH})을 찾지 못함");
            return;
        }

        Material _material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
        if (_material == null)
        {
            _material = new Material(_shader);
            AssetDatabase.CreateAsset(_material, MATERIAL_PATH);
        }

        _material.shader = _shader;
        _material.SetColor(COLOR_ID, _settings.GlowColor);
        _material.enableInstancing = true;
        EditorUtility.SetDirty(_material);

        GameObject _root = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        _root.name = "RelicBeam";
        Object.DestroyImmediate(_root.GetComponent<Collider>());
        _root.transform.localScale = new Vector3(BEAM_WIDTH, 1f, BEAM_WIDTH);
        MeshRenderer _renderer = _root.GetComponent<MeshRenderer>();
        _renderer.sharedMaterial = _material;
        _renderer.shadowCastingMode = ShadowCastingMode.Off;
        _renderer.receiveShadows = false;
        _renderer.lightProbeUsage = LightProbeUsage.Off;
        _renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        GameObject _prefab = PrefabUtility.SaveAsPrefabAsset(_root, PREFAB_PATH);
        Object.DestroyImmediate(_root);
        AssetDatabase.SaveAssets();
        Debug.Log($"[유물 빛기둥] 프리팹 저장: {PREFAB_PATH}");

        InstallInOpenScene(_prefab);
    }

    private static void InstallInOpenScene(GameObject _prefab)
    {
        UnityEngine.SceneManagement.Scene _scene = EditorSceneManager.GetActiveScene();
        CoopLifetimeScope _scope = Object.FindFirstObjectByType<CoopLifetimeScope>();
        if (_scene.name != SCENE_NAME || _scope == null)
        {
            Debug.Log($"[유물 빛기둥] {SCENE_NAME}을 열고 다시 실행하면 씬에도 연결한다.");
            return;
        }

        SerializedObject _serialized = new(_scope);
        _serialized.FindProperty("_relicBeamPrefab").objectReferenceValue = _prefab;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(_scene);
        EditorSceneManager.SaveScene(_scene);
    }
}
