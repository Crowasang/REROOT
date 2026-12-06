using System.Linq;
using UnityEditor;
using UnityEngine;

// 메뉴 REROOT/Validate Upgrade Tree: 카탈로그와 트리 프리팹을 검사해 콘솔에 결과를 남긴다.
// 쿼터뷰(기본 카탈로그 ↔ 일반 강화 + 환생 영구 강화 트리)와 협동(협동 카탈로그 ↔ Tab 강화창)을 따로 검사한다.
// 강화를 추가하거나 노드를 옮긴 뒤 한 번 돌린다.
public static class UpgradeTreeValidatorMenu
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_01_Default.asset";
    private const string TREE_PREFAB_PATH = "Assets/_Project/Prefabs/UI/UpgradeTreePanel.prefab";
    private const string PRESTIGE_PREFAB_PATH = "Assets/_Project/Prefabs/UI/PrestigeTreePanel.prefab";
    private const string COOP_CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private const string COOP_PANEL_PREFAB_PATH = "Assets/_Project/Prefabs/UI/CoopUpgradePanel.prefab";

    [MenuItem("REROOT/Validate Upgrade Tree")]
    public static void Validate()
    {
        // 목재 강화는 일반 트리에, 씨앗 영구 강화는 환생 창에 놓는다. 두 곳의 노드를 합쳐서 검사한다.
        Check("강화 트리", CATALOG_PATH, TREE_PREFAB_PATH, PRESTIGE_PREFAB_PATH);
        Check("협동 강화창", COOP_CATALOG_PATH, COOP_PANEL_PREFAB_PATH);
    }

    private static void Check(string _label, string _catalogPath, params string[] _prefabPaths)
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(_catalogPath);
        GameObject[] _prefabs = _prefabPaths.Select(AssetDatabase.LoadAssetAtPath<GameObject>).ToArray();
        if (_catalog == null || _prefabs.Any(_prefab => _prefab == null))
        {
            Debug.LogWarning($"[{_label}] 카탈로그({_catalogPath}) 또는 트리 프리팹({string.Join(", ", _prefabPaths)})을 찾지 못함");
            return;
        }

        UpgradeData[] _nodes = _prefabs
            .SelectMany(_prefab => _prefab.GetComponentsInChildren<UpgradeNodeView>(true))
            .Select(_node => _node.Data)
            .ToArray();
        var _warnings = UpgradeTreeValidator.Validate(_catalog, _nodes);
        if (_warnings.Count == 0)
        {
            Debug.Log($"[{_label}] 문제 없음 (노드 {_nodes.Length}개)");
            return;
        }

        foreach (string _warning in _warnings)
        {
            Debug.LogWarning($"[{_label}] {_warning}", _prefabs[0]);
        }
    }
}
