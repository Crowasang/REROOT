using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Coop/Build Reroot Panel: 협동 강화 카탈로그의 씨앗 강화로 REROOT 화면 프리팹(RerootPanel)을 만든다.
// 노드 자리는 Tab 강화창과 같은 배치(갈래마다 밑에서 위로 한 칸씩)를 쓴다. 다시 돌리면 프리팹을 새로 만든다.
// 지금 열린 씬이 CoopScene이면 화면을 씬에 놓고 CoopLifetimeScope에 연결한다(이미 있으면 건너뛴다). 씬 저장은 직접 한다.
public static class RerootPanelBuilder
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private const string NODE_PREFAB_PATH = "Assets/_Project/Prefabs/UI/UpgradeNode.prefab";
    private const string LINE_PREFAB_PATH = "Assets/_Project/Prefabs/UI/UpgradeLine.prefab";
    private const string PANEL_PREFAB_PATH = "Assets/_Project/Prefabs/UI/RerootPanel.prefab";
    private const string SCENE_NAME = "CoopScene";
    private const int SORTING_ORDER = 25;

    private static readonly Color BACKGROUND_COLOR = new(0.01f, 0.02f, 0.01f, 0.96f);
    private static readonly Color CARD_COLOR = new(0.09f, 0.11f, 0.1f, 0.97f);
    private static readonly Color GOLD_COLOR = new(0.95f, 0.78f, 0.4f);
    private static readonly Color TEXT_COLOR = new(0.93f, 0.92f, 0.86f);
    private static readonly Color DIM_TEXT_COLOR = new(0.6f, 0.62f, 0.6f);

    [MenuItem("REROOT/Coop/Build Reroot Panel")]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PANEL_PREFAB_PATH) != null
            && !EditorUtility.DisplayDialog("REROOT 화면", "RerootPanel 프리팹을 새로 만듭니다. 손으로 옮긴 노드 자리는 사라집니다.", "만들기", "취소"))
        {
            return;
        }

        Rebuild();
    }

    /// <summary>묻지 않고 프리팹을 새로 만든다(메뉴와 에디터 스크립트가 쓴다).</summary>
    public static void Rebuild()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        GameObject _nodePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NODE_PREFAB_PATH);
        GameObject _linePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LINE_PREFAB_PATH);
        TMP_FontAsset _titleFont = EditorUiFactory.LoadFont(EditorUiFactory.TITLE_FONT_GUID);
        TMP_FontAsset _bodyFont = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        if (_catalog == null || _nodePrefab == null || _linePrefab == null || _titleFont == null || _bodyFont == null)
        {
            Debug.LogError("[REROOT 화면] 카탈로그·노드·선 프리팹·글꼴 중 하나를 찾지 못함");
            return;
        }

        GameObject _root = CreatePanel(_catalog, _nodePrefab, _linePrefab, _titleFont, _bodyFont);
        PrefabUtility.SaveAsPrefabAsset(_root, PANEL_PREFAB_PATH);
        Object.DestroyImmediate(_root);
        Debug.Log($"[REROOT 화면] 프리팹 저장: {PANEL_PREFAB_PATH}");

        InstallInOpenScene();
    }

    private static GameObject CreatePanel(UpgradeCatalog _catalog, GameObject _nodePrefab, GameObject _linePrefab,
        TMP_FontAsset _titleFont, TMP_FontAsset _bodyFont)
    {
        GameObject _root = new("RerootPanel", typeof(RectTransform));
        EditorUiFactory.Stretch((RectTransform)_root.transform);
        Canvas _canvas = _root.AddComponent<Canvas>();
        _canvas.overrideSorting = true;
        _canvas.sortingOrder = SORTING_ORDER;
        _root.AddComponent<GraphicRaycaster>();
        RerootPanel _panel = _root.AddComponent<RerootPanel>();

        // 창: 화면 전체를 덮어 게임 화면을 가린다.
        GameObject _window = EditorUiFactory.CreateChild("Window", _root.transform);
        EditorUiFactory.Stretch((RectTransform)_window.transform);
        _window.AddComponent<Image>().color = BACKGROUND_COLOR;
        CanvasGroup _canvasGroup = _window.AddComponent<CanvasGroup>();

        TMP_Text _title = EditorUiFactory.CreateText("Title", _window.transform, "REBIRTH", _titleFont, 64f, GOLD_COLOR, true);
        EditorUiFactory.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(900f, 90f));
        Sprite _seedIcon = AssetDatabase.LoadAssetAtPath<Sprite>(EditorUiFactory.SEED_ICON_PATH);
        TMP_Text _gained = EditorUiFactory.CreateIconText("SeedsGainedText", _window.transform, _seedIcon, 40f, "+0 seeds", _bodyFont, 34f, GOLD_COLOR,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -135f), 44f);
        TMP_Text _seeds = EditorUiFactory.CreateIconText("SeedsText", _window.transform, _seedIcon, 32f, "Seeds 0", _bodyFont, 28f, TEXT_COLOR,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-170f, -180f), 38f);
        TMP_Text _prestige = EditorUiFactory.CreateText("PrestigeText", _window.transform, "Rebirths 0", _bodyFont, 28f, DIM_TEXT_COLOR, false);
        EditorUiFactory.Place(_prestige.rectTransform, new Vector2(0.5f, 1f), new Vector2(170f, -180f), new Vector2(320f, 38f));

        Button _start = EditorUiFactory.CreateButton("StartButton", _window.transform, "Start", _bodyFont, 30f, GOLD_COLOR, CARD_COLOR, true);
        EditorUiFactory.Place((RectTransform)_start.transform, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(260f, 70f));
        TMP_Text _waiting = EditorUiFactory.CreateText("WaitingNotice", _window.transform, "Waiting for host...", _bodyFont, 28f, DIM_TEXT_COLOR, true);
        EditorUiFactory.Place(_waiting.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(600f, 70f));

        // 트리: 스크롤 칸(씨앗 표시 아래, 시작 버튼 위) 안에 선을 먼저(뒤에) 두고 노드를 그 위에 놓는다.
        ScrollRect _scroll = CoopUpgradePanelBuilder.CreateTreeArea(_window.transform, 40f, 40f, 220f, 130f, out RectTransform _contentRect);
        GameObject _content = _contentRect.gameObject;
        GameObject _lineRoot = EditorUiFactory.CreateChild("Lines", _content.transform);
        EditorUiFactory.Place((RectTransform)_lineRoot.transform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GameObject _lineTemplate = (GameObject)PrefabUtility.InstantiatePrefab(_linePrefab, _lineRoot.transform);
        _lineTemplate.name = "LineTemplate";
        Vector2 _treeSize = CoopUpgradePanelBuilder.PlaceNodes(CoopUpgradePanelBuilder.Filter(_catalog, UpgradeCurrency.Seed), _nodePrefab, _content.transform);
        CoopUpgradePanelBuilder.FitTree(_scroll, _contentRect, _treeSize);
        UpgradeTreeView _tree = CoopUpgradePanelBuilder.CreateTreeView(_content, _contentRect, _lineRoot, _lineTemplate, _window.transform, _bodyFont);

        SerializedObject _serialized = new(_panel);
        _serialized.FindProperty("_window").objectReferenceValue = _window;
        _serialized.FindProperty("_canvasGroup").objectReferenceValue = _canvasGroup;
        _serialized.FindProperty("_tree").objectReferenceValue = _tree;
        _serialized.FindProperty("_seedsGainedText").objectReferenceValue = _gained;
        _serialized.FindProperty("_seedsText").objectReferenceValue = _seeds;
        _serialized.FindProperty("_prestigeText").objectReferenceValue = _prestige;
        _serialized.FindProperty("_startButton").objectReferenceValue = _start;
        _serialized.FindProperty("_waitingNotice").objectReferenceValue = _waiting.gameObject;
        _serialized.ApplyModifiedPropertiesWithoutUndo();

        _window.SetActive(false);
        return _root;
    }

    // 열린 씬이 CoopScene이면 REROOT 화면을 HUD Canvas에 놓고 CoopLifetimeScope에 연결한다.
    private static void InstallInOpenScene()
    {
        UnityEngine.SceneManagement.Scene _scene = EditorSceneManager.GetActiveScene();
        CoopLifetimeScope _scope = Object.FindFirstObjectByType<CoopLifetimeScope>();
        if (_scene.name != SCENE_NAME || _scope == null)
        {
            Debug.Log($"[REROOT 화면] {SCENE_NAME}을 열고 다시 실행하면 씬에도 놓는다.");
            return;
        }

        SerializedObject _scopeSerialized = new(_scope);
        SerializedProperty _panelProperty = _scopeSerialized.FindProperty("_rerootPanel");
        if (_panelProperty.objectReferenceValue != null)
        {
            return;
        }

        CoopHud _hud = Object.FindFirstObjectByType<CoopHud>(FindObjectsInactive.Include);
        Canvas _canvas = _hud != null ? _hud.GetComponentInParent<Canvas>(true).rootCanvas : null;
        if (_canvas == null)
        {
            Debug.LogError("[REROOT 화면] CoopHud가 든 Canvas를 찾지 못함");
            return;
        }

        GameObject _instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PANEL_PREFAB_PATH), _canvas.transform);
        _instance.transform.SetAsLastSibling();
        Undo.RegisterCreatedObjectUndo(_instance, "Install Reroot Panel");
        _panelProperty.objectReferenceValue = _instance.GetComponent<RerootPanel>();
        _scopeSerialized.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(_scene);
        Debug.Log("[REROOT 화면] CoopScene에 놓고 CoopLifetimeScope에 연결했다. 씬을 저장한다.");
    }
}
