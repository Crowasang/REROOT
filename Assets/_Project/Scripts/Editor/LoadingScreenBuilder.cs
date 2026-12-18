using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Build Loading Screen: 접속 중 로딩 화면 프리팹(LoadingScreen)을 만들고 RootLifetimeScope 프리팹에 넣는다.
// 다시 돌리면 프리팹을 새로 만든다. 조작키를 바꿀 때는 CONTROLS만 고치고 메뉴를 다시 돌린다(번역은 LocalizationTable_01_Default).
public static class LoadingScreenBuilder
{
    private const string PREFAB_PATH = "Assets/_Project/Prefabs/UI/LoadingScreen.prefab";
    private const string ROOT_SCOPE_PATH = "Assets/_Project/Prefabs/Core/RootLifetimeScope.prefab";
    // 모든 화면(ESC 메뉴·엔딩 창 등) 위.
    private const int SORTING_ORDER = 100;
    private const float ROW_HEIGHT = 64f;
    private const float ROW_GAP = 14f;

    private static readonly Color BACKGROUND_COLOR = new(0.07f, 0.09f, 0.07f, 1f);
    private static readonly Color GOLD_COLOR = new(0.95f, 0.78f, 0.4f);
    private static readonly Color TEXT_COLOR = new(0.95f, 0.94f, 0.88f);
    private static readonly Color KEY_COLOR = new(1f, 1f, 1f, 0.1f);

    // (할 일, 키, 키 글자를 번역하나). E(분쇄기)는 분쇄기 근처 안내가, Q(순간이동)는 HUD 칸이 알려 주므로 넣지 않는다.
    private static readonly (string _action, string _key, bool _localizeKey)[] CONTROLS =
    {
        ("Move", "WASD", false),
        ("Look", "Mouse", true),
        ("Chop", "Left Click", true),
        ("Jump", "Space", true),
        ("Upgrades", "Tab", false),
        ("Menu", "Esc", false),
    };

    [MenuItem("REROOT/Build Loading Screen")]
    public static void Build()
    {
        TMP_FontAsset _titleFont = EditorUiFactory.LoadFont(EditorUiFactory.TITLE_FONT_GUID);
        TMP_FontAsset _bodyFont = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        if (_titleFont == null || _bodyFont == null)
        {
            Debug.LogError("[로딩 화면] 글꼴을 찾지 못함");
            return;
        }

        GameObject _root = CreateScreen(_titleFont, _bodyFont);
        GameObject _prefab = PrefabUtility.SaveAsPrefabAsset(_root, PREFAB_PATH);
        Object.DestroyImmediate(_root);
        Debug.Log($"[로딩 화면] 프리팹 저장: {PREFAB_PATH}");

        LinkToRootScope(_prefab.GetComponent<LoadingScreenView>());
    }

    private static GameObject CreateScreen(TMP_FontAsset _titleFont, TMP_FontAsset _bodyFont)
    {
        GameObject _root = new("LoadingScreen", typeof(RectTransform));
        _root.layer = LayerMask.NameToLayer("UI");
        Canvas _canvas = _root.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = SORTING_ORDER;
        CanvasScaler _scaler = _root.AddComponent<CanvasScaler>();
        _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        _scaler.referenceResolution = new Vector2(1920f, 1080f);
        _scaler.matchWidthOrHeight = 0.5f;
        _root.AddComponent<GraphicRaycaster>();
        LoadingScreenView _view = _root.AddComponent<LoadingScreenView>();

        // 배경이 클릭을 받아 아래 화면(접속 창 등)이 눌리지 않는다.
        GameObject _window = EditorUiFactory.CreateChild("Window", _root.transform);
        EditorUiFactory.Stretch((RectTransform)_window.transform);
        _window.AddComponent<Image>().color = BACKGROUND_COLOR;

        TMP_Text _title = EditorUiFactory.CreateText("Title", _window.transform, "Loading...", _titleFont, 72f, GOLD_COLOR, true);
        EditorUiFactory.Place(_title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1200f, 110f));

        float _y = 140f;
        foreach ((string _action, string _key, bool _localizeKey) in CONTROLS)
        {
            AddRow(_window.transform, _action, _key, _localizeKey, _bodyFont, _y);
            _y -= ROW_HEIGHT + ROW_GAP;
        }

        _window.SetActive(false);

        SerializedObject _serialized = new(_view);
        _serialized.FindProperty("_window").objectReferenceValue = _window;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _root;
    }

    // 한 줄: 왼쪽에 할 일(오른쪽 정렬), 오른쪽에 키 칸.
    private static void AddRow(Transform _parent, string _action, string _key, bool _localizeKey, TMP_FontAsset _font, float _y)
    {
        TMP_Text _actionText = EditorUiFactory.CreateText($"{_action}Action", _parent, _action, _font, 36f, TEXT_COLOR, true);
        _actionText.alignment = TextAlignmentOptions.MidlineRight;
        EditorUiFactory.Place(_actionText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-190f, _y), new Vector2(340f, ROW_HEIGHT));

        GameObject _keyBox = EditorUiFactory.CreateChild($"{_action}Key", _parent);
        EditorUiFactory.Place((RectTransform)_keyBox.transform, new Vector2(0.5f, 0.5f), new Vector2(150f, _y), new Vector2(260f, ROW_HEIGHT));
        Image _keyImage = _keyBox.AddComponent<Image>();
        _keyImage.color = KEY_COLOR;
        _keyImage.raycastTarget = false;

        TMP_Text _keyText = EditorUiFactory.CreateText("Label", _keyBox.transform, _key, _font, 32f, GOLD_COLOR, _localizeKey);
        EditorUiFactory.Stretch(_keyText.rectTransform);
    }

    private static void LinkToRootScope(LoadingScreenView _prefab)
    {
        GameObject _contents = PrefabUtility.LoadPrefabContents(ROOT_SCOPE_PATH);
        try
        {
            SerializedObject _scope = new(_contents.GetComponent<RootLifetimeScope>());
            _scope.FindProperty("_loadingScreenPrefab").objectReferenceValue = _prefab;
            _scope.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(_contents, ROOT_SCOPE_PATH);
            Debug.Log("[로딩 화면] RootLifetimeScope에 연결");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(_contents);
        }
    }
}
