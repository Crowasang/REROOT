using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 정화 셰이더를 빌드에 남긴다: PurifySettings에 셰이더 에셋을 넣고, 숲 재질(나무 2종·오염 나무·유물 나무·땅 소품·바닥)이 쓰는
// 키워드 조합마다 정화 셰이더 대리 재질을 만들어 넣는다. 실행 중 복제본은 빌드가 모르는 재질이라 이게 없으면
// 셰이더와 키워드 변형(잎 알파 컷 등)이 빌드에서 빠진다. 숲 재질을 바꾸면 다시 실행한다.
public static class PurifyVariantBuilder
{
    private const string SETTINGS = "Assets/_Project/Data/Coop/PurifySettings_01_Default.asset";
    private const string COOP = "Assets/_Project/Data/Coop/CoopSettings_01_Default.asset";
    private const string RENDER = "Assets/_Project/Data/Forest/ForestRenderSettings_01_Default.asset";
    private const string RELICS = "Assets/_Project/Data/Coop/RelicSettings_01_Default.asset";
    private const string FLOOR = "Assets/_Project/Art/Varco/Ground/M_Ground_01_ForestFloor.mat";
    // 숲 북쪽 너머 세계수(WorldTreePresenter가 정화 복제본을 끼운다)
    private const string WORLD_TREE = "Assets/_Project/Art/Varco/Trees/Tree_11_WorldTree/Mat_11_WorldTree.mat";
    private const string SHADER = "Assets/_Project/Art/Shaders/Shader_01_Purify.shader";
    private const string VARIANT_DIR = "Assets/_Project/Art/Shaders/Variants";
    private const string WORLD_TREE_KEYWORD = "_WORLD_TREE";
    private const string LIT = "Universal Render Pipeline/Lit";

    [MenuItem("REROOT/Coop/Build Purify Variants")]
    public static void Build()
    {
        PurifySettings _settings = AssetDatabase.LoadAssetAtPath<PurifySettings>(SETTINGS);
        Shader _shader = AssetDatabase.LoadAssetAtPath<Shader>(SHADER);
        List<string> _keys = ForestSourceMaterials().Select(KeywordKey).Append(WorldTreeKey()).Distinct().OrderBy(_k => _k).ToList();

        if (!AssetDatabase.IsValidFolder(VARIANT_DIR))
        {
            AssetDatabase.CreateFolder("Assets/_Project/Art/Shaders", "Variants");
        }

        // 옛 대리 재질은 지우고 지금 조합으로 다시 만든다.
        foreach (string _guid in AssetDatabase.FindAssets("t:Material", new[] { VARIANT_DIR }))
        {
            AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(_guid));
        }

        List<Material> _variants = new();
        for (int _i = 0; _i < _keys.Count; _i++)
        {
            // 쓰러지는 나무(TreePopRenderer)는 RenderMeshInstanced로 그리므로 인스턴싱 변형도 빌드에 남겨야 한다.
            Material _material = new(_shader) { enableInstancing = true };
            foreach (string _keyword in _keys[_i].Split(' ').Where(_k => _k.Length > 0))
            {
                _material.EnableKeyword(_keyword);
            }

            // 값이 켜짐(1)으로 남으면 유니티가 재질을 다시 저장할 때 키워드를 지워, 빌드에서 바닥의 변형이 빠진다.
            if (_material.IsKeywordEnabled("_SPECULARHIGHLIGHTS_OFF"))
            {
                _material.SetFloat("_SpecularHighlights", 0f);
            }

            AssetDatabase.CreateAsset(_material, $"{VARIANT_DIR}/M_PurifyVariant_{_i + 1:00}.mat");
            _variants.Add(_material);
        }

        SerializedObject _so = new(_settings);
        _so.FindProperty("_shader").objectReferenceValue = _shader;
        SerializedProperty _list = _so.FindProperty("_variantMaterials");
        _list.arraySize = _variants.Count;
        for (int _i = 0; _i < _variants.Count; _i++)
        {
            _list.GetArrayElementAtIndex(_i).objectReferenceValue = _variants[_i];
        }
        _so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        Debug.Log($"[PurifyVariantBuilder] 키워드 조합 {_variants.Count}개: {string.Join(" | ", _keys)}");
    }

    /// <summary>숲 나무 2종·오염 나무·유물 나무·땅 소품·바닥·세계수의 URP Lit 재질(정화 복제본이 만들어지는 원본)</summary>
    public static List<Material> ForestSourceMaterials()
    {
        List<GameObject> _prefabs = new();
        StageData _stage = AssetDatabase.LoadAssetAtPath<CoopSettings>(COOP).TreeLayoutStage;
        if (_stage != null)
        {
            if (_stage.PrimaryTree != null && _stage.PrimaryTree.Prefab != null) _prefabs.Add(_stage.PrimaryTree.Prefab.gameObject);
            if (_stage.SecondaryTree != null && _stage.SecondaryTree.Prefab != null) _prefabs.Add(_stage.SecondaryTree.Prefab.gameObject);
            for (int _corruption = 1; _corruption <= _stage.CorruptedCount; _corruption++)
            {
                TreeData _tree = _stage.CorruptedTreeAt(_corruption);
                if (_tree != null && _tree.Prefab != null) _prefabs.Add(_tree.Prefab.gameObject);
            }
        }
        TreeData _relicTree = AssetDatabase.LoadAssetAtPath<RelicSettings>(RELICS).Tree;
        if (_relicTree != null && _relicTree.Prefab != null) _prefabs.Add(_relicTree.Prefab.gameObject);
        foreach (GroundPropKind _kind in AssetDatabase.LoadAssetAtPath<ForestRenderSettings>(RENDER).GroundProps)
        {
            if (_kind.Prefab != null) _prefabs.Add(_kind.Prefab);
        }

        List<Material> _materials = _prefabs
            .SelectMany(_p => _p.GetComponentsInChildren<Renderer>(true))
            .SelectMany(_r => _r.sharedMaterials)
            .ToList();
        _materials.Add(AssetDatabase.LoadAssetAtPath<Material>(FLOOR));
        _materials.Add(AssetDatabase.LoadAssetAtPath<Material>(WORLD_TREE));
        return _materials.Where(_m => _m != null && _m.shader != null && _m.shader.name == LIT).Distinct().ToList();
    }

    /// <summary>세계수 재질의 키워드 + 껍질·금(_WORLD_TREE, WorldTreePresenter가 실행 중에 켠다)</summary>
    public static string WorldTreeKey()
    {
        Material _material = AssetDatabase.LoadAssetAtPath<Material>(WORLD_TREE);
        IEnumerable<string> _keywords = _material != null ? _material.shaderKeywords : System.Array.Empty<string>();
        return string.Join(" ", _keywords.Append(WORLD_TREE_KEYWORD).OrderBy(_k => _k));
    }

    /// <summary>재질이 켠 키워드를 정렬해 한 줄로(같은 줄 = 같은 셰이더 변형)</summary>
    public static string KeywordKey(Material _material) => string.Join(" ", _material.shaderKeywords.OrderBy(_k => _k));
}
