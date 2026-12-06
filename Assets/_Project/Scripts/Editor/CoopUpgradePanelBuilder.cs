using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Coop/Build Upgrade Panel: 협동 강화 카탈로그로 Tab 강화창 프리팹(CoopUpgradePanel)을 만든다.
// 노드 자리는 UpgradeTreeLayout(갈래마다 밑에서 위로 한 칸씩)으로 정한다. 다시 돌리면 프리팹을 새로 만든다(손으로 옮긴 자리는 사라진다).
// 지금 열린 씬이 CoopScene이면 강화창·TeamUpgradeSync를 씬에 놓고 CoopLifetimeScope에 연결한다(이미 있으면 건너뛴다). 씬 저장은 직접 한다.
public static class CoopUpgradePanelBuilder
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private const string NODE_PREFAB_PATH = "Assets/_Project/Prefabs/UI/UpgradeNode.prefab";
    private const string LINE_PREFAB_PATH = "Assets/_Project/Prefabs/UI/UpgradeLine.prefab";
    private const string PANEL_PREFAB_PATH = "Assets/_Project/Prefabs/UI/CoopUpgradePanel.prefab";
    private const string SCENE_NAME = "CoopScene";

    private const float COLUMN_SPACING = 230f;
    private const float ROW_SPACING = 190f;
    private const int SORTING_ORDER = 20;

    private static readonly Color DIM_COLOR = new(0.02f, 0.03f, 0.02f, 0.82f);
    private static readonly Color CARD_COLOR = new(0.09f, 0.11f, 0.1f, 0.97f);
    private static readonly Color GOLD_COLOR = new(0.95f, 0.78f, 0.4f);
    private static readonly Color TEXT_COLOR = new(0.93f, 0.92f, 0.86f);
    private static readonly Color DIM_TEXT_COLOR = new(0.6f, 0.62f, 0.6f);

    [MenuItem("REROOT/Coop/Build Upgrade Panel")]
    public static void Build()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        GameObject _nodePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NODE_PREFAB_PATH);
        GameObject _linePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LINE_PREFAB_PATH);
        if (_catalog == null || _nodePrefab == null || _linePrefab == null)
        {
            Debug.LogError($"[협동 강화창] 카탈로그({CATALOG_PATH}) 또는 노드·선 프리팹을 찾지 못함");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(PANEL_PREFAB_PATH) != null
            && !EditorUtility.DisplayDialog("협동 강화창", "CoopUpgradePanel 프리팹을 새로 만듭니다. 손으로 옮긴 노드 자리는 사라집니다.", "만들기", "취소"))
        {
            return;
        }

        TMP_FontAsset _titleFont = EditorUiFactory.LoadFont(EditorUiFactory.TITLE_FONT_GUID);
        TMP_FontAsset _bodyFont = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        if (_titleFont == null || _bodyFont == null)
        {
            Debug.LogError("[협동 강화창] Cinzel·Nunito 글꼴 에셋을 찾지 못해 만들지 않는다(기본 글꼴은 한글이 안 보인다). 글꼴을 먼저 가져온다.");
            return;
        }

        GameObject _root = CreatePanel(_catalog, _nodePrefab, _linePrefab, _titleFont, _bodyFont);
        PrefabUtility.SaveAsPrefabAsset(_root, PANEL_PREFAB_PATH);
        Object.DestroyImmediate(_root);
        Debug.Log($"[협동 강화창] 프리팹 저장: {PANEL_PREFAB_PATH}");

        InstallInOpenScene(_catalog);
    }

    private static GameObject CreatePanel(UpgradeCatalog _catalog, GameObject _nodePrefab, GameObject _linePrefab,
        TMP_FontAsset _titleFont, TMP_FontAsset _bodyFont)
    {
        // 루트: 늘 켜져 있어 Tab을 받는다. 다른 HUD 위에 그리도록 따로 정렬한다.
        GameObject _root = new("CoopUpgradePanel", typeof(RectTransform));
        EditorUiFactory.Stretch((RectTransform)_root.transform);
        Canvas _canvas = _root.AddComponent<Canvas>();
        _canvas.overrideSorting = true;
        _canvas.sortingOrder = SORTING_ORDER;
        _root.AddComponent<GraphicRaycaster>();
        CoopUpgradePanel _panel = _root.AddComponent<CoopUpgradePanel>();

        // 창: 화면 전체를 어둡게 덮어 뒤(게임 화면, 나가기 버튼)를 누르지 못하게 한다.
        GameObject _window = EditorUiFactory.CreateChild("Window", _root.transform);
        EditorUiFactory.Stretch((RectTransform)_window.transform);
        _window.AddComponent<Image>().color = DIM_COLOR;
        CanvasGroup _canvasGroup = _window.AddComponent<CanvasGroup>();

        TMP_Text _title = EditorUiFactory.CreateText("Title", _window.transform, "TEAM UPGRADES", _titleFont, 52f, GOLD_COLOR, true);
        EditorUiFactory.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(900f, 80f));

        TMP_Text _moneyLabel = EditorUiFactory.CreateText("MoneyLabel", _window.transform, "Team money", _bodyFont, 24f, DIM_TEXT_COLOR, true);
        EditorUiFactory.Place(_moneyLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -125f), new Vector2(400f, 34f));
        TMP_Text _money = EditorUiFactory.CreateText("MoneyText", _window.transform, "0", _bodyFont, 36f, TEXT_COLOR, false);
        EditorUiFactory.Place(_money.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -165f), new Vector2(400f, 46f));

        TMP_Text _hint = EditorUiFactory.CreateText("Hint", _window.transform, "Tab to close", _bodyFont, 22f, DIM_TEXT_COLOR, true);
        EditorUiFactory.Place(_hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(600f, 34f));

        Button _closeButton = EditorUiFactory.CreateButton("CloseButton", _window.transform, "Close", _bodyFont, 26f, CARD_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_closeButton.transform, new Vector2(1f, 1f), new Vector2(-130f, -70f), new Vector2(180f, 60f));

        // 트리: 선을 먼저(뒤에) 두고 노드를 그 위에 놓는다.
        GameObject _content = EditorUiFactory.CreateChild("Content", _window.transform);
        RectTransform _contentRect = (RectTransform)_content.transform;
        EditorUiFactory.Place(_contentRect, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), Vector2.zero);

        GameObject _lineRoot = EditorUiFactory.CreateChild("Lines", _content.transform);
        EditorUiFactory.Place((RectTransform)_lineRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GameObject _lineTemplate = (GameObject)PrefabUtility.InstantiatePrefab(_linePrefab, _lineRoot.transform);
        _lineTemplate.name = "LineTemplate";

        PlaceNodes(_catalog, _nodePrefab, _content.transform);

        // 툴팁: 맨 위에 그리도록 창의 마지막 자식.
        GameObject _tooltip = EditorUiFactory.CreateChild("Tooltip", _window.transform);
        RectTransform _tooltipRect = (RectTransform)_tooltip.transform;
        _tooltipRect.pivot = new Vector2(0.5f, 0f);
        _tooltipRect.sizeDelta = new Vector2(380f, 130f);
        Image _tooltipImage = _tooltip.AddComponent<Image>();
        _tooltipImage.color = CARD_COLOR;
        _tooltipImage.raycastTarget = false;
        TMP_Text _tooltipTitle = EditorUiFactory.CreateText("TooltipTitle", _tooltip.transform, "Name", _bodyFont, 26f, GOLD_COLOR, false);
        EditorUiFactory.Place(_tooltipTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(350f, 34f));
        TMP_Text _tooltipBody = EditorUiFactory.CreateText("TooltipBody", _tooltip.transform, "Description", _bodyFont, 20f, TEXT_COLOR, false);
        EditorUiFactory.Place(_tooltipBody.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -16f), new Vector2(350f, 76f));
        _tooltipTitle.raycastTarget = false;
        _tooltipBody.raycastTarget = false;

        SerializedObject _serialized = new(_panel);
        _serialized.FindProperty("_window").objectReferenceValue = _window;
        _serialized.FindProperty("_canvasGroup").objectReferenceValue = _canvasGroup;
        _serialized.FindProperty("_moneyText").objectReferenceValue = _money;
        _serialized.FindProperty("_closeButton").objectReferenceValue = _closeButton;
        _serialized.FindProperty("_content").objectReferenceValue = _contentRect;
        _serialized.FindProperty("_lineRoot").objectReferenceValue = _lineRoot.transform;
        _serialized.FindProperty("_linePrefab").objectReferenceValue = _lineTemplate.GetComponent<Image>();
        _serialized.FindProperty("_tooltip").objectReferenceValue = _tooltipRect;
        _serialized.FindProperty("_tooltipTitle").objectReferenceValue = _tooltipTitle;
        _serialized.FindProperty("_tooltipBody").objectReferenceValue = _tooltipBody;
        _serialized.ApplyModifiedPropertiesWithoutUndo();

        _window.SetActive(false);
        return _root;
    }

    private static void PlaceNodes(UpgradeCatalog _catalog, GameObject _nodePrefab, Transform _parent)
    {
        Dictionary<UpgradeData, Vector2Int> _cells = UpgradeTreeLayout.Compute(_catalog.Upgrades);
        int _columns = 1;
        int _rows = 1;
        foreach (Vector2Int _cell in _cells.Values)
        {
            _columns = Mathf.Max(_columns, _cell.x + 1);
            _rows = Mathf.Max(_rows, _cell.y + 1);
        }

        foreach (UpgradeData _upgrade in _catalog.Upgrades)
        {
            if (_upgrade == null || !_cells.TryGetValue(_upgrade, out Vector2Int _cell))
            {
                continue;
            }

            GameObject _node = (GameObject)PrefabUtility.InstantiatePrefab(_nodePrefab, _parent);
            _node.name = $"Node_{_upgrade.Id}";
            RectTransform _rect = (RectTransform)_node.transform;
            _rect.anchorMin = _rect.anchorMax = new Vector2(0.5f, 0.5f);
            // 가운데 정렬. 줄은 위로 갈수록 커지므로 y는 그대로 더한다(밑에서 위로).
            _rect.anchoredPosition = new Vector2(
                (_cell.x - (_columns - 1) * 0.5f) * COLUMN_SPACING,
                (_cell.y - (_rows - 1) * 0.5f) * ROW_SPACING);

            SerializedObject _serialized = new(_node.GetComponent<UpgradeNodeView>());
            _serialized.FindProperty("_data").objectReferenceValue = _upgrade;
            _serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // 열린 씬이 CoopScene이면 강화창과 TeamUpgradeSync를 놓고 CoopLifetimeScope에 연결한다.
    private static void InstallInOpenScene(UpgradeCatalog _catalog)
    {
        UnityEngine.SceneManagement.Scene _scene = EditorSceneManager.GetActiveScene();
        CoopLifetimeScope _scope = Object.FindFirstObjectByType<CoopLifetimeScope>();
        if (_scene.name != SCENE_NAME || _scope == null)
        {
            Debug.Log($"[협동 강화창] {SCENE_NAME}을 열고 다시 실행하면 씬에도 놓는다.");
            return;
        }

        SerializedObject _scopeSerialized = new(_scope);
        _scopeSerialized.FindProperty("_upgradeCatalog").objectReferenceValue = _catalog;

        SerializedProperty _panelProperty = _scopeSerialized.FindProperty("_upgradePanel");
        if (_panelProperty.objectReferenceValue == null)
        {
            CoopHud _hud = Object.FindFirstObjectByType<CoopHud>(FindObjectsInactive.Include);
            Canvas _canvas = _hud != null ? _hud.GetComponentInParent<Canvas>(true).rootCanvas : null;
            if (_canvas == null)
            {
                Debug.LogError("[협동 강화창] CoopHud가 든 Canvas를 찾지 못함");
                return;
            }

            GameObject _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PANEL_PREFAB_PATH);
            GameObject _instance = (GameObject)PrefabUtility.InstantiatePrefab(_prefab, _canvas.transform);
            _instance.transform.SetAsLastSibling();
            Undo.RegisterCreatedObjectUndo(_instance, "Install Coop Upgrade Panel");
            _panelProperty.objectReferenceValue = _instance.GetComponent<CoopUpgradePanel>();
        }

        SerializedProperty _syncProperty = _scopeSerialized.FindProperty("_teamUpgradeSync");
        if (_syncProperty.objectReferenceValue == null)
        {
            SerializedProperty _moneySync = _scopeSerialized.FindProperty("_teamMoneySync");
            Transform _parent = _moneySync.objectReferenceValue is Component _money ? _money.transform.parent : null;

            GameObject _syncObject = new("TeamUpgradeSync");
            _syncObject.transform.SetParent(_parent, false);
            NetworkObject _networkObject = _syncObject.AddComponent<NetworkObject>();
            TeamUpgradeSync _sync = _syncObject.AddComponent<TeamUpgradeSync>();
            Undo.RegisterCreatedObjectUndo(_syncObject, "Install Team Upgrade Sync");
            _syncProperty.objectReferenceValue = _sync;

            // 씬에 놓인 NetworkObject는 참가자가 지우지 않도록 목록에 넣는다(CoopNetworkBootstrap).
            SerializedProperty _sceneObjects = _scopeSerialized.FindProperty("_sceneNetworkObjects");
            _sceneObjects.arraySize++;
            _sceneObjects.GetArrayElementAtIndex(_sceneObjects.arraySize - 1).objectReferenceValue = _networkObject;
        }

        _scopeSerialized.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(_scene);
        Debug.Log("[협동 강화창] CoopScene에 강화창·TeamUpgradeSync를 놓고 CoopLifetimeScope에 연결했다. 씬을 저장한다.");
    }
}
