using System.Linq;
using UnityEditor;
using UnityEngine;

// 메뉴 REROOT/Validate Upgrade Tree: 카탈로그와 트리 프리팹을 검사해 콘솔에 결과를 남긴다.
// 협동 카탈로그와 Tab 강화창(CoopUpgradePanel)의 카드·REROOT 화면(RerootPanel)의 노드를 맞춰 본다.
// 강화를 추가하거나 노드를 옮긴 뒤 한 번 돌린다.
public static class UpgradeTreeValidatorMenu
{
    private const string COOP_CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private const string COOP_PANEL_PREFAB_PATH = "Assets/_Project/Prefabs/UI/CoopUpgradePanel.prefab";
    private const string REROOT_PANEL_PREFAB_PATH = "Assets/_Project/Prefabs/UI/RerootPanel.prefab";

    // 돈 강화는 Tab 강화창, 씨앗 강화는 REROOT 화면에 있으므로 두 프리팹의 노드를 합쳐 카탈로그와 맞춘다.
    [MenuItem("REROOT/Validate Upgrade Tree")]
    public static void Validate()
    {
        Check("협동 강화창", COOP_CATALOG_PATH, COOP_PANEL_PREFAB_PATH, REROOT_PANEL_PREFAB_PATH);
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
            .SelectMany(_prefab => _prefab.GetComponentsInChildren<UpgradeNodeView>(true).Select(_node => _node.Data)
                .Concat(_prefab.GetComponentsInChildren<UpgradeCardView>(true).Select(_card => _card.Data)
                    // Tab 창 씨앗 탭은 보기용 사본이다. 씨앗 강화는 REROOT 화면 노드로만 센다.
                    .Where(_data => _data == null || _data.Currency == UpgradeCurrency.Wood)))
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
