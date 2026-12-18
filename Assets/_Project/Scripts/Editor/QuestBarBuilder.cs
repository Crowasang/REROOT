using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Coop/Build Quest Bar: 열린 CoopScene의 HUD 위 가운데에 퀘스트 칸(크림색 둥근 칸: 키 그림 + 할 일)과
// 그 아래 +보상 칸을 만들고 CoopLifetimeScope에 연결한다. 다시 돌리면 새로 만든다. 씬 저장은 직접 한다.
public static class QuestBarBuilder
{
    private const string ROOT_NAME = "QuestBar";
    private const string PANEL_SPRITE_PATH = "Assets/_Project/Art/UI/UI_RoundRect.png";
    private const string MOUSE_ICON_PATH = "Assets/_Project/Art/UI/Icon_04_MouseLeft.png";
    private const float BAR_TOP = -36f;
    private const float BAR_HEIGHT = 68f;
    private const float REWARD_TOP = -116f;
    private const float REWARD_HEIGHT = 48f;
    private const float KEY_HEIGHT = 42f;

    private static readonly Color PANEL_COLOR = new(0.99f, 0.95f, 0.86f, 0.96f);
    private static readonly Color PANEL_SHADOW_COLOR = new(0.35f, 0.27f, 0.16f, 0.45f);
    private static readonly Color KEY_COLOR = Color.white;
    private static readonly Color KEY_SHADOW_COLOR = new(0.62f, 0.55f, 0.43f, 1f);
    private static readonly Color TEXT_COLOR = new(0.23f, 0.29f, 0.2f);
    private static readonly Color REWARD_TEXT_COLOR = new(0.72f, 0.43f, 0.05f);

    [MenuItem("REROOT/Coop/Build Quest Bar")]
    public static void Build()
    {
        CoopHud _hud = Object.FindFirstObjectByType<CoopHud>(FindObjectsInactive.Include);
        CoopLifetimeScope _scope = Object.FindFirstObjectByType<CoopLifetimeScope>(FindObjectsInactive.Include);
        TMP_FontAsset _font = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        Sprite _panel = AssetDatabase.LoadAssetAtPath<Sprite>(PANEL_SPRITE_PATH);
        Sprite _mouse = AssetDatabase.LoadAssetAtPath<Sprite>(MOUSE_ICON_PATH);
        if (_hud == null || _scope == null || _font == null || _panel == null || _mouse == null)
        {
            Debug.LogError("[퀘스트 칸] CoopScene을 열고 돌린다(HUD·LifetimeScope·글꼴·그림 중 없는 것이 있음)");
            return;
        }

        Transform _content = ((GameObject)new SerializedObject(_hud).FindProperty("_root").objectReferenceValue).transform;
        Transform _old = _content.Find(ROOT_NAME);
        if (_old != null)
        {
            Object.DestroyImmediate(_old.gameObject);
        }

        GameObject _root = EditorUiFactory.CreateChild(ROOT_NAME, _content);
        EditorUiFactory.Stretch((RectTransform)_root.transform);

        RectTransform _bar = CreatePill("Bar", _root.transform, _panel, BAR_TOP, BAR_HEIGHT, 28);
        GameObject _keyCap = CreateKeyCap(_bar, _panel, _font, out TMP_Text _keyText);
        GameObject _mouseIcon = CreateMouseIcon(_bar, _mouse);
        TMP_Text _task = CreateLabel("TaskText", _bar, _font, 30f, TEXT_COLOR);

        RectTransform _reward = CreatePill("Reward", _root.transform, _panel, REWARD_TOP, REWARD_HEIGHT, 22);
        CanvasGroup _rewardGroup = _reward.gameObject.AddComponent<CanvasGroup>();
        _rewardGroup.blocksRaycasts = false;
        _rewardGroup.interactable = false;
        TMP_Text _rewardText = CreateLabel("RewardText", _reward, _font, 26f, REWARD_TEXT_COLOR);

        _bar.gameObject.SetActive(false);
        _reward.gameObject.SetActive(false);

        QuestBarView _view = _root.AddComponent<QuestBarView>();
        SerializedObject _serialized = new(_view);
        _serialized.FindProperty("_bar").objectReferenceValue = _bar;
        _serialized.FindProperty("_keyCap").objectReferenceValue = _keyCap;
        _serialized.FindProperty("_keyText").objectReferenceValue = _keyText;
        _serialized.FindProperty("_mouseIcon").objectReferenceValue = _mouseIcon;
        _serialized.FindProperty("_taskText").objectReferenceValue = _task;
        _serialized.FindProperty("_reward").objectReferenceValue = _rewardGroup;
        _serialized.FindProperty("_rewardText").objectReferenceValue = _rewardText;
        _serialized.ApplyModifiedPropertiesWithoutUndo();

        SerializedObject _scopeSerialized = new(_scope);
        _scopeSerialized.FindProperty("_questBarView").objectReferenceValue = _view;
        _scopeSerialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(_scope.gameObject.scene);
        Debug.Log("[퀘스트 칸] 만들고 CoopLifetimeScope에 연결");
    }

    // 위 가운데 크림색 둥근 칸. 너비는 안의 내용에 맞춰 늘어난다.
    private static RectTransform CreatePill(string _name, Transform _parent, Sprite _sprite, float _top, float _height, int _padding)
    {
        GameObject _pill = EditorUiFactory.CreateChild(_name, _parent);
        RectTransform _rect = (RectTransform)_pill.transform;
        _rect.pivot = new Vector2(0.5f, 1f);
        EditorUiFactory.Place(_rect, new Vector2(0.5f, 1f), new Vector2(0f, _top), new Vector2(0f, _height));
        AddPanel(_pill, _sprite, PANEL_COLOR, PANEL_SHADOW_COLOR);
        AddRow(_pill, _padding, 16f);
        _pill.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        return _rect;
    }

    // 키보드 키: 흰 둥근 네모 + 아래쪽 두께. 글자가 길면(WASD) 옆으로 늘어난다.
    private static GameObject CreateKeyCap(Transform _parent, Sprite _sprite, TMP_FontAsset _font, out TMP_Text _label)
    {
        GameObject _cap = EditorUiFactory.CreateChild("KeyCap", _parent);
        AddPanel(_cap, _sprite, KEY_COLOR, KEY_SHADOW_COLOR);
        AddRow(_cap, 13, 0f);
        LayoutElement _size = _cap.AddComponent<LayoutElement>();
        _size.minWidth = KEY_HEIGHT;
        _size.preferredHeight = KEY_HEIGHT;
        _label = CreateLabel("KeyText", _cap.transform, _font, 24f, TEXT_COLOR);
        return _cap;
    }

    private static GameObject CreateMouseIcon(Transform _parent, Sprite _sprite)
    {
        GameObject _icon = EditorUiFactory.CreateChild("MouseIcon", _parent);
        Image _image = _icon.AddComponent<Image>();
        _image.sprite = _sprite;
        _image.preserveAspect = true;
        _image.raycastTarget = false;
        LayoutElement _size = _icon.AddComponent<LayoutElement>();
        _size.preferredWidth = 36f;
        _size.preferredHeight = 48f;
        return _icon;
    }

    private static TMP_Text CreateLabel(string _name, Transform _parent, TMP_FontAsset _font, float _size, Color _color)
    {
        TMP_Text _label = EditorUiFactory.CreateText(_name, _parent, string.Empty, _font, _size, _color, false);
        _label.fontStyle = FontStyles.Bold;
        _label.alignment = TextAlignmentOptions.Midline;
        _label.textWrappingMode = TextWrappingModes.NoWrap;
        return _label;
    }

    private static void AddPanel(GameObject _target, Sprite _sprite, Color _color, Color _shadowColor)
    {
        Image _image = _target.AddComponent<Image>();
        _image.sprite = _sprite;
        _image.type = Image.Type.Sliced;
        _image.color = _color;
        _image.raycastTarget = false;
        Shadow _shadow = _target.AddComponent<Shadow>();
        _shadow.effectColor = _shadowColor;
        _shadow.effectDistance = new Vector2(0f, -4f);
    }

    private static void AddRow(GameObject _target, int _padding, float _spacing)
    {
        HorizontalLayoutGroup _row = _target.AddComponent<HorizontalLayoutGroup>();
        _row.padding = new RectOffset(_padding, _padding, 0, 0);
        _row.spacing = _spacing;
        _row.childAlignment = TextAnchor.MiddleCenter;
        _row.childControlWidth = true;
        _row.childControlHeight = true;
        _row.childForceExpandWidth = false;
        _row.childForceExpandHeight = false;
    }
}
