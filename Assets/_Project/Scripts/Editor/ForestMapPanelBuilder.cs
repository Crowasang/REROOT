using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Coop/Build Forest Map: 숲 지도 창(ForestMapPanel) 프리팹을 새로 만들고, 열린 CoopScene의 HUD 캔버스에 없으면 놓아 CoopLifetimeScope에 연결한다.
// 가운데 큰 정사각 지도 위에 분쇄기(흰 네모)·세계수(보라 마름모)·나(노란 화살표)·다른 사람(하늘색 점)·찾은 유물(씨앗 아이콘)을 올린다. 씬 저장은 직접 한다.
public static class ForestMapPanelBuilder
{
    private const string PANEL_PREFAB_PATH = "Assets/_Project/Prefabs/UI/ForestMapPanel.prefab";
    private const string SCENE_NAME = "CoopScene";
    private const string KNOB_PATH = "UI/Skin/Knob.psd";
    // 강화창(20)과 같은 높이. 둘은 동시에 열리지 않는다.
    private const int SORTING_ORDER = 20;
    private const float MAP_SIZE = 840f;

    private static readonly Color DIM_COLOR = new(0.02f, 0.03f, 0.02f, 0.82f);
    private static readonly Color FRAME_COLOR = new(0.09f, 0.11f, 0.1f, 0.97f);
    private static readonly Color GOLD_COLOR = new(0.95f, 0.78f, 0.4f);
    private static readonly Color TEXT_COLOR = new(0.95f, 0.94f, 0.88f);
    private static readonly Color GRINDER_COLOR = Color.white;
    private static readonly Color WORLD_TREE_COLOR = new(0.78f, 0.45f, 1f);
    private static readonly Color ME_COLOR = new(1f, 0.86f, 0.2f);
    private static readonly Color OTHER_COLOR = new(0.45f, 0.85f, 1f);

    [MenuItem("REROOT/Coop/Build Forest Map")]
    public static void Build()
    {
        TMP_FontAsset _titleFont = EditorUiFactory.LoadFont(EditorUiFactory.TITLE_FONT_GUID);
        TMP_FontAsset _bodyFont = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        Sprite _seedIcon = AssetDatabase.LoadAssetAtPath<Sprite>(EditorUiFactory.SEED_ICON_PATH);
        Sprite _knob = AssetDatabase.GetBuiltinExtraResource<Sprite>(KNOB_PATH);
        if (_titleFont == null || _bodyFont == null || _seedIcon == null || _knob == null)
        {
            Debug.LogError("[숲 지도] 글꼴·씨앗 아이콘·기본 동그라미 그림 중 없는 것이 있음");
            return;
        }

        GameObject _root = CreatePanel(_titleFont, _bodyFont, _seedIcon, _knob);
        PrefabUtility.SaveAsPrefabAsset(_root, PANEL_PREFAB_PATH);
        Object.DestroyImmediate(_root);
        Debug.Log($"[숲 지도] 프리팹 저장: {PANEL_PREFAB_PATH}");
        InstallInScene();
    }

    private static GameObject CreatePanel(TMP_FontAsset _titleFont, TMP_FontAsset _bodyFont, Sprite _seedIcon, Sprite _knob)
    {
        // 루트: 늘 켜져 있어 M을 받는다. 다른 HUD 위에 그리도록 따로 정렬한다.
        GameObject _root = new("ForestMapPanel", typeof(RectTransform));
        EditorUiFactory.Stretch((RectTransform)_root.transform);
        Canvas _canvas = _root.AddComponent<Canvas>();
        _canvas.overrideSorting = true;
        _canvas.sortingOrder = SORTING_ORDER;
        _root.AddComponent<GraphicRaycaster>();
        ForestMapPanel _panel = _root.AddComponent<ForestMapPanel>();

        // 창: 화면 전체를 어둡게 덮는다.
        GameObject _window = EditorUiFactory.CreateChild("Window", _root.transform);
        EditorUiFactory.Stretch((RectTransform)_window.transform);
        _window.AddComponent<Image>().color = DIM_COLOR;

        TMP_Text _title = EditorUiFactory.CreateText("Title", _window.transform, "Forest Map (M)", _titleFont, 44f, GOLD_COLOR, true);
        EditorUiFactory.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(900f, 60f));

        GameObject _frame = EditorUiFactory.CreateChild("MapFrame", _window.transform);
        EditorUiFactory.Place((RectTransform)_frame.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(MAP_SIZE + 16f, MAP_SIZE + 16f));
        _frame.AddComponent<Image>().color = FRAME_COLOR;

        GameObject _mapObject = EditorUiFactory.CreateChild("Map", _frame.transform);
        RectTransform _mapRect = (RectTransform)_mapObject.transform;
        EditorUiFactory.Place(_mapRect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(MAP_SIZE, MAP_SIZE));
        RawImage _map = _mapObject.AddComponent<RawImage>();
        _map.raycastTarget = false;

        // 표시는 지도 칸의 자식이라 앵커 0~1이 곧 지도 좌표다. 뒤에 만든 것이 위에 그려진다.
        RectTransform _relic = CreateMarker("RelicTemplate", _mapRect, _seedIcon, Color.white, 26f);
        RectTransform _grinder = CreateMarker("Grinder", _mapRect, null, GRINDER_COLOR, 16f);
        RectTransform _worldTree = CreateMarker("WorldTree", _mapRect, null, WORLD_TREE_COLOR, 20f);
        _worldTree.localRotation = Quaternion.Euler(0f, 0f, 45f);
        RectTransform _other = CreateMarker("OtherTemplate", _mapRect, _knob, OTHER_COLOR, 16f);
        RectTransform _me = CreateMarker("Me", _mapRect, _knob, ME_COLOR, 18f);
        // 화살표 끝: 나 표시 위쪽에 붙은 작은 세모(돌린 네모). 바라보는 쪽을 가리킨다.
        RectTransform _nose = CreateMarker("Nose", _me, null, ME_COLOR, 10f);
        _nose.anchorMin = _nose.anchorMax = new Vector2(0.5f, 1f);
        _nose.anchoredPosition = new Vector2(0f, 2f);
        _nose.localRotation = Quaternion.Euler(0f, 0f, 45f);
        _relic.gameObject.SetActive(false);
        _other.gameObject.SetActive(false);

        TMP_Text _felled = EditorUiFactory.CreateText("FelledText", _window.transform, "Felled 0.0%", _bodyFont, 30f, TEXT_COLOR, false);
        EditorUiFactory.Place(_felled.rectTransform, new Vector2(0.5f, 0f), new Vector2(-220f, 44f), new Vector2(420f, 50f));
        TMP_Text _left = EditorUiFactory.CreateText("TreesLeftText", _window.transform, "Trees left 0", _bodyFont, 30f, TEXT_COLOR, false);
        EditorUiFactory.Place(_left.rectTransform, new Vector2(0.5f, 0f), new Vector2(220f, 44f), new Vector2(420f, 50f));

        TMP_Text _hint = EditorUiFactory.CreateText("ZoomHint", _window.transform, "Scroll to zoom", _bodyFont, 24f, TEXT_COLOR, true);
        EditorUiFactory.Place(_hint.rectTransform, new Vector2(0.5f, 1f), new Vector2(330f, -90f), new Vector2(340f, 40f));

        SerializedObject _serialized = new(_panel);
        _serialized.FindProperty("_window").objectReferenceValue = _window;
        _serialized.FindProperty("_map").objectReferenceValue = _map;
        _serialized.FindProperty("_felledText").objectReferenceValue = _felled;
        _serialized.FindProperty("_treesLeftText").objectReferenceValue = _left;
        _serialized.FindProperty("_grinderMarker").objectReferenceValue = _grinder;
        _serialized.FindProperty("_worldTreeMarker").objectReferenceValue = _worldTree;
        _serialized.FindProperty("_meMarker").objectReferenceValue = _me;
        _serialized.FindProperty("_otherTemplate").objectReferenceValue = _other;
        _serialized.FindProperty("_relicTemplate").objectReferenceValue = _relic;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        _window.SetActive(false);
        return _root;
    }

    private static RectTransform CreateMarker(string _name, RectTransform _parent, Sprite _sprite, Color _color, float _size)
    {
        GameObject _object = EditorUiFactory.CreateChild(_name, _parent);
        RectTransform _rect = (RectTransform)_object.transform;
        EditorUiFactory.Place(_rect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(_size, _size));
        Image _image = _object.AddComponent<Image>();
        _image.sprite = _sprite;
        _image.color = _color;
        _image.preserveAspect = true;
        _image.raycastTarget = false;
        return _rect;
    }

    private static void InstallInScene()
    {
        CoopLifetimeScope _scope = Object.FindFirstObjectByType<CoopLifetimeScope>(FindObjectsInactive.Include);
        if (_scope == null || _scope.gameObject.scene.name != SCENE_NAME)
        {
            Debug.LogWarning("[숲 지도] CoopScene이 열려 있지 않아 씬에는 놓지 않음");
            return;
        }

        SerializedObject _scopeSerialized = new(_scope);
        SerializedProperty _panelProperty = _scopeSerialized.FindProperty("_forestMapPanel");
        if (_panelProperty.objectReferenceValue == null)
        {
            CoopHud _hud = Object.FindFirstObjectByType<CoopHud>(FindObjectsInactive.Include);
            Canvas _canvas = _hud != null ? _hud.GetComponentInParent<Canvas>(true).rootCanvas : null;
            if (_canvas == null)
            {
                Debug.LogError("[숲 지도] CoopHud가 든 Canvas를 찾지 못함");
                return;
            }

            GameObject _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PANEL_PREFAB_PATH);
            GameObject _instance = (GameObject)PrefabUtility.InstantiatePrefab(_prefab, _canvas.transform);
            _instance.transform.SetAsLastSibling();
            Undo.RegisterCreatedObjectUndo(_instance, "Install Forest Map Panel");
            _panelProperty.objectReferenceValue = _instance.GetComponent<ForestMapPanel>();
        }

        _scopeSerialized.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(_scope.gameObject.scene);
        Debug.Log("[숲 지도] 씬에 놓고 CoopLifetimeScope에 연결");
    }
}
