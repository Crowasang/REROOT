using System.Linq;
using UnityEditor;
using UnityEngine;

// 메뉴 REROOT/Validate Upgrade Tree: 기본 카탈로그와 트리 프리팹(일반 강화 + 환생 영구 강화)을 검사해 콘솔에 결과를 남긴다.
// 강화를 추가하거나 노드를 옮긴 뒤 한 번 돌린다.
public static class UpgradeTreeValidatorMenu
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_01_Default.asset";
    private const string TREE_PREFAB_PATH = "Assets/_Project/Prefabs/UI/UpgradeTreePanel.prefab";
    private const string PRESTIGE_PREFAB_PATH = "Assets/_Project/Prefabs/UI/PrestigeTreePanel.prefab";

    [MenuItem("REROOT/Validate Upgrade Tree")]
    public static void Validate()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        GameObject _treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TREE_PREFAB_PATH);
        GameObject _prestigePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PRESTIGE_PREFAB_PATH);
        if (_catalog == null || _treePrefab == null || _prestigePrefab == null)
        {
            Debug.LogWarning($"[강화 트리] 카탈로그({CATALOG_PATH}) 또는 트리 프리팹({TREE_PREFAB_PATH}, {PRESTIGE_PREFAB_PATH})을 찾지 못함");
            return;
        }

        // 목재 강화는 일반 트리에, 씨앗 영구 강화는 환생 창에 놓는다. 두 곳의 노드를 합쳐서 검사한다.
        UpgradeData[] _nodes = _treePrefab.GetComponentsInChildren<UpgradeNodeView>(true)
            .Concat(_prestigePrefab.GetComponentsInChildren<UpgradeNodeView>(true))
            .Select(_node => _node.Data)
            .ToArray();
        var _warnings = UpgradeTreeValidator.Validate(_catalog, _nodes);
        if (_warnings.Count == 0)
        {
            Debug.Log($"[강화 트리] 문제 없음 (노드 {_nodes.Length}개)");
            return;
        }

        foreach (string _warning in _warnings)
        {
            Debug.LogWarning($"[강화 트리] {_warning}", _treePrefab);
        }
    }
}
