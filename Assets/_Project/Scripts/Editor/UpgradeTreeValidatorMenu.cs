using System.Linq;
using UnityEditor;
using UnityEngine;

// 메뉴 REROOT/Validate Upgrade Tree: 기본 카탈로그와 트리 프리팹을 검사해 콘솔에 결과를 남긴다.
// 강화를 추가하거나 노드를 옮긴 뒤 한 번 돌린다.
public static class UpgradeTreeValidatorMenu
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_01_Default.asset";
    private const string TREE_PREFAB_PATH = "Assets/_Project/Prefabs/UI/UpgradeTreePanel.prefab";

    [MenuItem("REROOT/Validate Upgrade Tree")]
    public static void Validate()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        GameObject _treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TREE_PREFAB_PATH);
        if (_catalog == null || _treePrefab == null)
        {
            Debug.LogWarning($"[강화 트리] 카탈로그({CATALOG_PATH}) 또는 트리 프리팹({TREE_PREFAB_PATH})을 찾지 못함");
            return;
        }

        UpgradeData[] _nodes = _treePrefab.GetComponentsInChildren<UpgradeNodeView>(true).Select(_node => _node.Data).ToArray();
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
