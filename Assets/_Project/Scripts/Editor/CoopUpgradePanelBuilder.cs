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
    private static readonly Vector2 NODE_SIZE = new(170f, 150f);
    private const float TREE_PADDING = 40f;
    // 줄여도 글자가 읽히는 최소 비율. 이보다 넓으면 가로로 스크롤한다.
    private const float MIN_TREE_SCALE = 0.7f;
    private static readonly Vector2 REFERENCE_SIZE = new(1920f, 1080f);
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

        Rebuild(_catalog, _nodePrefab, _linePrefab);
    }

    /// <summary>묻지 않고 프리팹을 새로 만든다(메뉴와 에디터 스크립트가 쓴다).</summary>
    public static void Rebuild()
    {
        Rebuild(AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH),
            AssetDatabase.LoadAssetAtPath<GameObject>(NODE_PREFAB_PATH),
            AssetDatabase.LoadAssetAtPath<GameObject>(LINE_PREFAB_PATH));
    }

    private static void Rebuild(UpgradeCatalog _catalog, GameObject _nodePrefab, GameObject _linePrefab)
    {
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

        TMP_Text _title = EditorUiFactory.CreateText("Title", _window.transform, "UPGRADES", _titleFont, 52f, GOLD_COLOR, true);
        EditorUiFactory.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(900f, 80f));

        TMP_Text _moneyLabel = EditorUiFactory.CreateText("MoneyLabel", _window.transform, "Money", _bodyFont, 24f, DIM_TEXT_COLOR, true);
        EditorUiFactory.Place(_moneyLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -125f), new Vector2(400f, 34f));
        TMP_Text _money = EditorUiFactory.CreateText("MoneyText", _window.transform, "0", _bodyFont, 36f, TEXT_COLOR, false);
        EditorUiFactory.Place(_money.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -165f), new Vector2(400f, 46f));

        TMP_Text _hint = EditorUiFactory.CreateText("Hint", _window.transform, "Tab to close", _bodyFont, 22f, DIM_TEXT_COLOR, true);
        EditorUiFactory.Place(_hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(600f, 34f));

        Button _closeButton = EditorUiFactory.CreateButton("CloseButton", _window.transform, "Close", _bodyFont, 26f, CARD_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_closeButton.transform, new Vector2(1f, 1f), new Vector2(-130f, -70f), new Vector2(180f, 60f));

        // 트리: 스크롤 칸(REROOT 카드·돈 표시 아래, 힌트 위) 안에 선을 먼저(뒤에) 두고 노드를 그 위에 놓는다.
        ScrollRect _scroll = CreateTreeArea(_window.transform, 40f, 40f, 300f, 90f, out RectTransform _contentRect);
        GameObject _content = _contentRect.gameObject;

        GameObject _lineRoot = EditorUiFactory.CreateChild("Lines", _content.transform);
        EditorUiFactory.Place((RectTransform)_lineRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GameObject _lineTemplate = (GameObject)PrefabUtility.InstantiatePrefab(_linePrefab, _lineRoot.transform);
        _lineTemplate.name = "LineTemplate";

        Vector2 _treeSize = PlaceNodes(Filter(_catalog, UpgradeCurrency.Wood), _nodePrefab, _content.transform);
        FitTree(_scroll, _contentRect, _treeSize);

        // REROOT 카드(왼쪽 위, 트리 칸 위): 값은 모두에게, 버튼은 호스트에게만.
        GameObject _card = EditorUiFactory.CreateChild("RerootCard", _window.transform);
        EditorUiFactory.Place((RectTransform)_card.transform, new Vector2(0f, 1f), new Vector2(180f, -160f), new Vector2(280f, 250f));
        _card.AddComponent<Image>().color = CARD_COLOR;
        TMP_Text _cardTitle = EditorUiFactory.CreateText("Title", _card.transform, "REROOT", _titleFont, 34f, GOLD_COLOR, true);
        EditorUiFactory.Place(_cardTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(260f, 44f));
        TMP_Text _costLabel = EditorUiFactory.CreateText("CostLabel", _card.transform, "Cost", _bodyFont, 20f, DIM_TEXT_COLOR, true);
        EditorUiFactory.Place(_costLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(260f, 28f));
        TMP_Text _costText = EditorUiFactory.CreateText("CostText", _card.transform, "0", _bodyFont, 30f, TEXT_COLOR, false);
        EditorUiFactory.Place(_costText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -102f), new Vector2(260f, 38f));
        TMP_Text _seedsText = EditorUiFactory.CreateText("SeedsText", _card.transform, "+0 seeds", _bodyFont, 24f, GOLD_COLOR, false);
        EditorUiFactory.Place(_seedsText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(260f, 32f));
        Button _rerootButton = EditorUiFactory.CreateButton("RerootButton", _card.transform, "Reroot", _bodyFont, 26f, GOLD_COLOR, CARD_COLOR, true);
        EditorUiFactory.Place((RectTransform)_rerootButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 45f), new Vector2(220f, 56f));
        TMP_Text _hostOnly = EditorUiFactory.CreateText("HostOnlyNotice", _card.transform, "Only the host can reroot", _bodyFont, 20f, DIM_TEXT_COLOR, true);
        EditorUiFactory.Place(_hostOnly.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 45f), new Vector2(260f, 56f));
        // 마지막 숲(환생 스킬을 다 삼): 비용·버튼 대신 이 안내만 보인다.
        TMP_Text _finalNotice = EditorUiFactory.CreateText("FinalForestNotice", _card.transform, "Final forest: fell all 1,000,000 trees", _bodyFont, 24f, GOLD_COLOR, true);
        EditorUiFactory.Place(_finalNotice.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(250f, 120f));
        _finalNotice.gameObject.SetActive(false);

        // 확인 창: 화면 가운데, 트리 위에 그리도록 툴팁 앞에 둔다.
        GameObject _confirm = EditorUiFactory.CreateChild("RerootConfirm", _window.transform);
        EditorUiFactory.Stretch((RectTransform)_confirm.transform);
        _confirm.AddComponent<Image>().color = DIM_COLOR;
        GameObject _confirmBox = EditorUiFactory.CreateChild("Box", _confirm.transform);
        EditorUiFactory.Place((RectTransform)_confirmBox.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 260f));
        _confirmBox.AddComponent<Image>().color = CARD_COLOR;
        TMP_Text _confirmText = EditorUiFactory.CreateText("Message", _confirmBox.transform, "Reroot the forest? Money and upgrades reset.", _bodyFont, 28f, TEXT_COLOR, true);
        EditorUiFactory.Place(_confirmText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(560f, 110f));
        Button _confirmButton = EditorUiFactory.CreateButton("ConfirmButton", _confirmBox.transform, "Reroot", _bodyFont, 26f, GOLD_COLOR, CARD_COLOR, true);
        EditorUiFactory.Place((RectTransform)_confirmButton.transform, new Vector2(0.5f, 0f), new Vector2(-130f, 55f), new Vector2(220f, 60f));
        Button _confirmCancel = EditorUiFactory.CreateButton("CancelButton", _confirmBox.transform, "Cancel", _bodyFont, 26f, DIM_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_confirmCancel.transform, new Vector2(0.5f, 0f), new Vector2(130f, 55f), new Vector2(220f, 60f));

        UpgradeTreeView _tree = CreateTreeView(_content, _contentRect, _lineRoot, _lineTemplate, _window.transform, _bodyFont);

        SerializedObject _serialized = new(_panel);
        _serialized.FindProperty("_window").objectReferenceValue = _window;
        _serialized.FindProperty("_canvasGroup").objectReferenceValue = _canvasGroup;
        _serialized.FindProperty("_moneyText").objectReferenceValue = _money;
        _serialized.FindProperty("_closeButton").objectReferenceValue = _closeButton;
        _serialized.FindProperty("_tree").objectReferenceValue = _tree;
        _serialized.FindProperty("_rerootCostText").objectReferenceValue = _costText;
        _serialized.FindProperty("_rerootSeedsText").objectReferenceValue = _seedsText;
        _serialized.FindProperty("_rerootButton").objectReferenceValue = _rerootButton;
        _serialized.FindProperty("_hostOnlyNotice").objectReferenceValue = _hostOnly.gameObject;
        _serialized.FindProperty("_finalForestNotice").objectReferenceValue = _finalNotice.gameObject;
        SerializedProperty _details = _serialized.FindProperty("_rerootDetails");
        GameObject[] _detailObjects = { _costLabel.gameObject, _costText.gameObject, _seedsText.gameObject };
        _details.arraySize = _detailObjects.Length;
        for (int i = 0; i < _detailObjects.Length; i++)
        {
            _details.GetArrayElementAtIndex(i).objectReferenceValue = _detailObjects[i];
        }
        _serialized.FindProperty("_confirmDialog").objectReferenceValue = _confirm;
        _serialized.FindProperty("_confirmButton").objectReferenceValue = _confirmButton;
        _serialized.FindProperty("_confirmCancelButton").objectReferenceValue = _confirmCancel;
        _serialized.ApplyModifiedPropertiesWithoutUndo();

        _window.SetActive(false);
        return _root;
    }

    /// <summary>트리 뷰를 _content에 붙이고 툴팁(창의 마지막 자식, 맨 위에 그림)을 만든다. REROOT 화면 빌더도 쓴다.</summary>
    public static UpgradeTreeView CreateTreeView(GameObject _content, RectTransform _contentRect, GameObject _lineRoot, GameObject _lineTemplate,
        Transform _window, TMP_FontAsset _bodyFont)
    {
        GameObject _tooltip = EditorUiFactory.CreateChild("Tooltip", _window);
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

        UpgradeTreeView _tree = _content.AddComponent<UpgradeTreeView>();
        SerializedObject _serialized = new(_tree);
        _serialized.FindProperty("_content").objectReferenceValue = _contentRect;
        _serialized.FindProperty("_lineRoot").objectReferenceValue = _lineRoot.transform;
        _serialized.FindProperty("_linePrefab").objectReferenceValue = _lineTemplate.GetComponent<Image>();
        _serialized.FindProperty("_tooltip").objectReferenceValue = _tooltipRect;
        _serialized.FindProperty("_tooltipTitle").objectReferenceValue = _tooltipTitle;
        _serialized.FindProperty("_tooltipBody").objectReferenceValue = _tooltipBody;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _tree;
    }

    /// <summary>카탈로그에서 한 화폐(돈 = Tab 창, 씨앗 = REROOT 화면)로 사는 강화만 순서대로 고른다.</summary>
    public static List<UpgradeData> Filter(UpgradeCatalog _catalog, UpgradeCurrency _currency)
    {
        List<UpgradeData> _result = new();
        foreach (UpgradeData _upgrade in _catalog.Upgrades)
        {
            if (_upgrade != null && _upgrade.Currency == _currency)
            {
                _result.Add(_upgrade);
            }
        }

        return _result;
    }

    /// <summary>
    /// 창 안에 트리용 가로 스크롤 칸(가장자리에서 띄운 거리, 기준 해상도 1920x1080)을 만들고 그 안의 Content를 돌려준다.
    /// REROOT 화면 빌더도 쓴다. 노드를 놓은 뒤 FitTree로 크기를 맞춘다.
    /// </summary>
    public static ScrollRect CreateTreeArea(Transform _window, float _left, float _right, float _top, float _bottom, out RectTransform _contentRect)
    {
        GameObject _viewport = EditorUiFactory.CreateChild("TreeViewport", _window);
        RectTransform _viewportRect = (RectTransform)_viewport.transform;
        _viewportRect.anchorMin = Vector2.zero;
        _viewportRect.anchorMax = Vector2.one;
        _viewportRect.offsetMin = new Vector2(_left, _bottom);
        _viewportRect.offsetMax = new Vector2(-_right, -_top);
        // 빈 곳을 끌거나 휠을 굴려도 스크롤되도록 보이지 않는 이미지를 깐다.
        _viewport.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        _viewport.AddComponent<RectMask2D>();

        GameObject _content = EditorUiFactory.CreateChild("Content", _viewport.transform);
        _contentRect = (RectTransform)_content.transform;
        EditorUiFactory.Place(_contentRect, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        ScrollRect _scroll = _viewport.AddComponent<ScrollRect>();
        _scroll.viewport = _viewportRect;
        _scroll.content = _contentRect;
        _scroll.vertical = false;
        _scroll.movementType = ScrollRect.MovementType.Clamped;
        // 감도를 음수로 둔다: 휠을 내리면 트리가 왼쪽으로 가서 오른쪽(다음) 갈래가 보인다.
        _scroll.scrollSensitivity = -60f;
        // 트리 밖(머리말·설명) 위에서 굴린 휠도 트리를 옆으로 움직이게 창에 연결한다.
        _window.gameObject.AddComponent<UpgradeTreeWheelScroll>().Bind(_scroll);
        return _scroll;
    }

    /// <summary>트리를 스크롤 칸에 맞춰 줄이고, 그래도 넓으면 왼쪽 끝부터 보이게 하고 가로 스크롤을 켠다.</summary>
    public static void FitTree(ScrollRect _scroll, RectTransform _contentRect, Vector2 _treeSize)
    {
        Vector2 _viewSize = REFERENCE_SIZE + _scroll.viewport.sizeDelta;
        float _scale = UpgradeTreeFit.Scale(_treeSize, _viewSize, MIN_TREE_SCALE);
        bool _needsScroll = UpgradeTreeFit.NeedsScroll(_treeSize, _viewSize, MIN_TREE_SCALE);

        Vector2 _anchor = new(_needsScroll ? 0f : 0.5f, 0.5f);
        _contentRect.anchorMin = _contentRect.anchorMax = _contentRect.pivot = _anchor;
        _contentRect.anchoredPosition = Vector2.zero;
        _contentRect.sizeDelta = _treeSize;
        _contentRect.localScale = new Vector3(_scale, _scale, 1f);
        _scroll.horizontal = _needsScroll;
    }

    /// <summary>노드를 갈래마다 밑에서 위로 한 칸씩 놓고 트리 크기(여백 포함)를 돌려준다. REROOT 화면 빌더도 쓴다.</summary>
    public static Vector2 PlaceNodes(IReadOnlyList<UpgradeData> _upgrades, GameObject _nodePrefab, Transform _parent)
    {
        Dictionary<UpgradeData, Vector2Int> _cells = UpgradeTreeLayout.Compute(_upgrades);
        int _columns = 1;
        int _rows = 1;
        foreach (Vector2Int _cell in _cells.Values)
        {
            _columns = Mathf.Max(_columns, _cell.x + 1);
            _rows = Mathf.Max(_rows, _cell.y + 1);
        }

        foreach (UpgradeData _upgrade in _upgrades)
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

        return new Vector2(
            (_columns - 1) * COLUMN_SPACING + NODE_SIZE.x + TREE_PADDING * 2f,
            (_rows - 1) * ROW_SPACING + NODE_SIZE.y + TREE_PADDING * 2f);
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
            // 씬에 놓인 NetworkObject는 NGO 씬 관리가 참가자 쪽 것과 맞춰 준다.
            _syncObject.AddComponent<NetworkObject>();
            TeamUpgradeSync _sync = _syncObject.AddComponent<TeamUpgradeSync>();
            Undo.RegisterCreatedObjectUndo(_syncObject, "Install Team Upgrade Sync");
            _syncProperty.objectReferenceValue = _sync;
        }

        _scopeSerialized.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(_scene);
        Debug.Log("[협동 강화창] CoopScene에 강화창·TeamUpgradeSync를 놓고 CoopLifetimeScope에 연결했다. 씬을 저장한다.");
    }
}
