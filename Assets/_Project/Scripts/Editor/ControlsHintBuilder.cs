using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Coop/Build Controls Hint: 열린 CoopScene의 HUD 아래 가운데에 조작키 안내 한 줄을 만들고
// CoopLifetimeScope에 연결한다. 다시 돌리면 새로 만든다. 씬 저장은 직접 한다.
// 조작키를 바꿀 때는 CONTROLS만 고치고 메뉴를 다시 돌린다(번역은 LocalizationTable_01_Default).
public static class ControlsHintBuilder
{
    private const string HINT_NAME = "ControlsHint";
    private const float BAR_HEIGHT = 48f;
    private const float BAR_BOTTOM = 30f;
    private const float FONT_SIZE = 24f;
    private const float PAIR_GAP = 34f;
    private const float KEY_GAP = 8f;
    private const float SIDE_PADDING = 28f;

    private static readonly Color BAR_COLOR = new(0f, 0f, 0f, 0.35f);
    private static readonly Color KEY_COLOR = new(0.95f, 0.78f, 0.4f);
    private static readonly Color TEXT_COLOR = new(0.95f, 0.94f, 0.88f);

    // (키, 할 일, 키 글자를 번역하나). E(분쇄기)는 분쇄기 근처 안내가, Q(순간이동)는 HUD 칸이 알려 주므로 넣지 않는다.
    private static readonly (string _key, string _action, bool _localizeKey)[] CONTROLS =
    {
        ("WASD", "Move", false),
        ("Mouse", "Look", true),
        ("Left Click", "Chop", true),
        ("Space", "Jump", true),
        ("Tab", "Upgrades", false),
        ("Esc", "Menu", false),
    };

    [MenuItem("REROOT/Coop/Build Controls Hint")]
    public static void Build()
    {
        CoopHud _hud = Object.FindFirstObjectByType<CoopHud>(FindObjectsInactive.Include);
        CoopLifetimeScope _scope = Object.FindFirstObjectByType<CoopLifetimeScope>(FindObjectsInactive.Include);
        TMP_FontAsset _font = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        if (_hud == null || _scope == null || _font == null)
        {
            Debug.LogError("[조작키 안내] CoopScene을 열고 돌린다(HUD·LifetimeScope·글꼴 중 없는 것이 있음)");
            return;
        }

        Transform _content = ((GameObject)new SerializedObject(_hud).FindProperty("_root").objectReferenceValue).transform;
        Transform _old = _content.Find(HINT_NAME);
        if (_old != null)
        {
            Object.DestroyImmediate(_old.gameObject);
        }

        ControlsHintView _view = CreateHint(_content, _font);

        SerializedObject _serializedScope = new(_scope);
        _serializedScope.FindProperty("_controlsHintView").objectReferenceValue = _view;
        _serializedScope.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(_scope.gameObject.scene);
        Debug.Log("[조작키 안내] 만들고 CoopLifetimeScope에 연결");
    }

    private static ControlsHintView CreateHint(Transform _content, TMP_FontAsset _font)
    {
        GameObject _hint = EditorUiFactory.CreateChild(HINT_NAME, _content);
        EditorUiFactory.Stretch((RectTransform)_hint.transform);
        ControlsHintView _view = _hint.AddComponent<ControlsHintView>();

        // 띠는 안내 글 폭에 맞춰 늘어난다(아래 가운데).
        GameObject _bar = EditorUiFactory.CreateChild("Bar", _hint.transform);
        RectTransform _barRect = (RectTransform)_bar.transform;
        _barRect.anchorMin = _barRect.anchorMax = new Vector2(0.5f, 0f);
        _barRect.pivot = new Vector2(0.5f, 0f);
        _barRect.anchoredPosition = new Vector2(0f, BAR_BOTTOM);
        _barRect.sizeDelta = new Vector2(0f, BAR_HEIGHT);
        CanvasGroup _group = _bar.AddComponent<CanvasGroup>();
        _group.blocksRaycasts = false;
        _group.interactable = false;
        Image _background = _bar.AddComponent<Image>();
        _background.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        _background.type = Image.Type.Sliced;
        _background.color = BAR_COLOR;
        _background.raycastTarget = false;
        HorizontalLayoutGroup _row = _bar.AddComponent<HorizontalLayoutGroup>();
        _row.padding = new RectOffset((int)SIDE_PADDING, (int)SIDE_PADDING, 0, 0);
        _row.spacing = PAIR_GAP;
        _row.childAlignment = TextAnchor.MiddleCenter;
        _row.childControlWidth = true;
        _row.childControlHeight = true;
        _row.childForceExpandWidth = false;
        _row.childForceExpandHeight = true;
        _bar.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        foreach ((string _key, string _action, bool _localizeKey) in CONTROLS)
        {
            AddPair(_bar.transform, _key, _action, _localizeKey, _font);
        }

        _bar.SetActive(false);

        SerializedObject _serialized = new(_view);
        _serialized.FindProperty("_group").objectReferenceValue = _group;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _view;
    }

    // 키(금색) + 할 일(흰색) 한 쌍.
    private static void AddPair(Transform _parent, string _key, string _action, bool _localizeKey, TMP_FontAsset _font)
    {
        GameObject _pair = EditorUiFactory.CreateChild($"{_action}Pair", _parent);
        HorizontalLayoutGroup _layout = _pair.AddComponent<HorizontalLayoutGroup>();
        _layout.spacing = KEY_GAP;
        _layout.childAlignment = TextAnchor.MiddleCenter;
        _layout.childControlWidth = true;
        _layout.childControlHeight = true;
        _layout.childForceExpandWidth = false;
        _layout.childForceExpandHeight = true;

        AddLabel(_pair.transform, "Key", _key, _localizeKey, KEY_COLOR, _font);
        AddLabel(_pair.transform, "Action", _action, true, TEXT_COLOR, _font);
    }

    private static void AddLabel(Transform _parent, string _name, string _text, bool _localize, Color _color, TMP_FontAsset _font)
    {
        TMP_Text _label = EditorUiFactory.CreateText(_name, _parent, _text, _font, FONT_SIZE, _color, _localize);
        _label.alignment = TextAlignmentOptions.Midline;
        _label.textWrappingMode = TextWrappingModes.NoWrap;
        _label.raycastTarget = false;
    }
}
