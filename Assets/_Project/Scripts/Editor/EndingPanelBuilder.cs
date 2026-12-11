using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Coop/Build Ending Panel: 엔딩 창 프리팹(EndingPanel)을 만든다. 다시 돌리면 프리팹을 새로 만든다.
// 지금 열린 씬이 CoopScene이면 창을 씬에 놓고 CoopLifetimeScope에 연결한다(이미 있으면 건너뛴다). 씬 저장은 직접 한다.
public static class EndingPanelBuilder
{
    private const string PANEL_PREFAB_PATH = "Assets/_Project/Prefabs/UI/EndingPanel.prefab";
    private const string SCENE_NAME = "CoopScene";
    // REROOT 화면(25)보다 위에 그린다.
    private const int SORTING_ORDER = 28;

    private static readonly Color BACKGROUND_COLOR = new(0.01f, 0.02f, 0.01f, 0.9f);
    private static readonly Color CARD_COLOR = new(0.09f, 0.11f, 0.1f, 0.97f);
    private static readonly Color GOLD_COLOR = new(0.95f, 0.78f, 0.4f);
    private static readonly Color TEXT_COLOR = new(0.93f, 0.92f, 0.86f);
    private static readonly Color DIM_COLOR = new(0.2f, 0.22f, 0.21f, 0.97f);

    [MenuItem("REROOT/Coop/Build Ending Panel")]
    public static void Build()
    {
        TMP_FontAsset _titleFont = EditorUiFactory.LoadFont(EditorUiFactory.TITLE_FONT_GUID);
        TMP_FontAsset _bodyFont = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        if (_titleFont == null || _bodyFont == null)
        {
            Debug.LogError("[엔딩 창] 글꼴을 찾지 못함");
            return;
        }

        GameObject _root = CreatePanel(_titleFont, _bodyFont);
        PrefabUtility.SaveAsPrefabAsset(_root, PANEL_PREFAB_PATH);
        Object.DestroyImmediate(_root);
        Debug.Log($"[엔딩 창] 프리팹 저장: {PANEL_PREFAB_PATH}");

        InstallInOpenScene();
    }

    private static GameObject CreatePanel(TMP_FontAsset _titleFont, TMP_FontAsset _bodyFont)
    {
        GameObject _root = new("EndingPanel", typeof(RectTransform));
        EditorUiFactory.Stretch((RectTransform)_root.transform);
        Canvas _canvas = _root.AddComponent<Canvas>();
        _canvas.overrideSorting = true;
        _canvas.sortingOrder = SORTING_ORDER;
        _root.AddComponent<GraphicRaycaster>();
        EndingPanel _panel = _root.AddComponent<EndingPanel>();

        GameObject _window = EditorUiFactory.CreateChild("Window", _root.transform);
        EditorUiFactory.Stretch((RectTransform)_window.transform);
        _window.AddComponent<Image>().color = BACKGROUND_COLOR;
        CanvasGroup _canvasGroup = _window.AddComponent<CanvasGroup>();

        TMP_Text _title = EditorUiFactory.CreateText("Title", _window.transform, "The forest is gone", _titleFont, 72f, GOLD_COLOR, true);
        EditorUiFactory.Place(_title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(1200f, 100f));
        TMP_Text _message = EditorUiFactory.CreateText("Message", _window.transform, "You felled all 1,000,000 trees together!", _bodyFont, 34f, TEXT_COLOR, true);
        EditorUiFactory.Place(_message.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 100f), new Vector2(1200f, 50f));
        TMP_Text _time = EditorUiFactory.CreateText("TimeText", _window.transform, "Play time 0m 00s", _bodyFont, 32f, GOLD_COLOR, false);
        EditorUiFactory.Place(_time.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(800f, 46f));
        TMP_Text _reroots = EditorUiFactory.CreateText("RerootText", _window.transform, "Rebirths 0", _bodyFont, 32f, GOLD_COLOR, false);
        EditorUiFactory.Place(_reroots.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -45f), new Vector2(800f, 46f));

        Button _continue = EditorUiFactory.CreateButton("ContinueButton", _window.transform, "Keep playing", _bodyFont, 28f, DIM_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_continue.transform, new Vector2(0.5f, 0.5f), new Vector2(-160f, -170f), new Vector2(280f, 70f));
        Button _toTitle = EditorUiFactory.CreateButton("TitleButton", _window.transform, "Title", _bodyFont, 28f, GOLD_COLOR, CARD_COLOR, true);
        EditorUiFactory.Place((RectTransform)_toTitle.transform, new Vector2(0.5f, 0.5f), new Vector2(160f, -170f), new Vector2(280f, 70f));

        _window.SetActive(false);

        SerializedObject _serialized = new(_panel);
        _serialized.FindProperty("_window").objectReferenceValue = _window;
        _serialized.FindProperty("_canvasGroup").objectReferenceValue = _canvasGroup;
        _serialized.FindProperty("_timeText").objectReferenceValue = _time;
        _serialized.FindProperty("_rerootText").objectReferenceValue = _reroots;
        _serialized.FindProperty("_continueButton").objectReferenceValue = _continue;
        _serialized.FindProperty("_titleButton").objectReferenceValue = _toTitle;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _root;
    }

    private static void InstallInOpenScene()
    {
        UnityEngine.SceneManagement.Scene _scene = EditorSceneManager.GetActiveScene();
        CoopLifetimeScope _scope = Object.FindFirstObjectByType<CoopLifetimeScope>();
        if (_scene.name != SCENE_NAME || _scope == null)
        {
            Debug.Log($"[엔딩 창] {SCENE_NAME}을 열고 다시 실행하면 씬에도 놓는다.");
            return;
        }

        SerializedObject _scopeSerialized = new(_scope);
        SerializedProperty _panelProperty = _scopeSerialized.FindProperty("_endingPanel");
        if (_panelProperty.objectReferenceValue != null)
        {
            return;
        }

        CoopHud _hud = Object.FindFirstObjectByType<CoopHud>(FindObjectsInactive.Include);
        Canvas _canvas = _hud != null ? _hud.GetComponentInParent<Canvas>(true).rootCanvas : null;
        if (_canvas == null)
        {
            Debug.LogError("[엔딩 창] CoopHud가 든 Canvas를 찾지 못함");
            return;
        }

        GameObject _instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PANEL_PREFAB_PATH), _canvas.transform);
        _instance.transform.SetAsLastSibling();
        Undo.RegisterCreatedObjectUndo(_instance, "Install Ending Panel");
        _panelProperty.objectReferenceValue = _instance.GetComponent<EndingPanel>();
        _scopeSerialized.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(_scene);
        Debug.Log("[엔딩 창] CoopScene에 놓고 CoopLifetimeScope에 연결했다. 씬을 저장한다.");
    }
}
