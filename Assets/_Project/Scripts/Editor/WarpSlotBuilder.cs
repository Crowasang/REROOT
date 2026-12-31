using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Coop/Build Giant Axe Slot · Build Cleansing Wave Slot: 열린 CoopScene의 HUD 왼쪽 아래 줄(SkillSlots)에
// 스킬 칸(길을 여는 도끼 우클릭, 정화의 물결 R)을 만들고 CoopLifetimeScope에 연결한다. 안 산 스킬 칸은 꺼져 있어 자리를 차지하지 않는다. 옛 "Q Warp" 글자(WarpText)는 지운다. 다시 돌리면 칸을 새로 만든다. 씬 저장은 직접 한다.
public static class WarpSlotBuilder
{
    private const string OLD_TEXT_NAME = "WarpText";
    private const string ROW_NAME = "SkillSlots";
    private const string AXE_SLOT_NAME = "GiantAxeSlot";
    private const string AXE_ICON_PATH = "Assets/_Project/Art/Varco/Icons/Icon_20_TitanEdge.png";
    private const string WAVE_SLOT_NAME = "CleansingWaveSlot";
    private const string WAVE_ICON_PATH = "Assets/_Project/Art/Varco/Icons/Icon_23_CleansingWave.png";
    private const float SLOT_SIZE = 96f;
    private const float ICON_INSET = 8f;
    private const float SLOT_SPACING = 16f;

    // 왼쪽부터 놓는 순서
    private static readonly string[] SLOT_ORDER = { AXE_SLOT_NAME, WAVE_SLOT_NAME };
    private static readonly Vector2 ROW_POSITION = new(40f, 30f);
    private static readonly Color FRAME_COLOR = new(0f, 0f, 0f, 0.45f);
    private static readonly Color SHADE_COLOR = new(0f, 0f, 0f, 0.65f);
    private static readonly Color TEXT_COLOR = new(0.95f, 0.94f, 0.88f);
    private static readonly Color KEY_COLOR = new(0.95f, 0.78f, 0.4f);

    [MenuItem("REROOT/Coop/Build Cleansing Wave Slot")]
    public static void BuildCleansingWave()
    {
        BuildSlot(WAVE_SLOT_NAME, "R", WAVE_ICON_PATH, "_cleansingWaveSlotView");
    }

    [MenuItem("REROOT/Coop/Build Giant Axe Slot")]
    public static void BuildGiantAxe()
    {
        BuildSlot(AXE_SLOT_NAME, "RMB", AXE_ICON_PATH, "_giantAxeSlotView");
    }

    private static void BuildSlot(string _name, string _key, string _iconPath, string _scopeField)
    {
        CoopHud _hud = Object.FindFirstObjectByType<CoopHud>(FindObjectsInactive.Include);
        CoopLifetimeScope _scope = Object.FindFirstObjectByType<CoopLifetimeScope>(FindObjectsInactive.Include);
        TMP_FontAsset _font = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        Sprite _icon = AssetDatabase.LoadAssetAtPath<Sprite>(_iconPath);
        if (_hud == null || _scope == null || _font == null || _icon == null)
        {
            Debug.LogError("[스킬 칸] CoopScene을 열고 돌린다(HUD·LifetimeScope·글꼴·아이콘 중 없는 것이 있음)");
            return;
        }

        Transform _content = ((GameObject)new SerializedObject(_hud).FindProperty("_root").objectReferenceValue).transform;
        DestroyChild(_content, OLD_TEXT_NAME);
        DestroyChild(_content, _name);
        Transform _row = FindOrCreateRow(_content);
        DestroyChild(_row, _name);

        WarpSlotView _view = CreateSlot(_row, _font, _icon, _name, _key);
        SortRow(_row);

        SerializedObject _serializedScope = new(_scope);
        _serializedScope.FindProperty(_scopeField).objectReferenceValue = _view;
        _serializedScope.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(_scope.gameObject.scene);
        Debug.Log($"[스킬 칸] {_name} 만들고 CoopLifetimeScope에 연결");
    }

    private static Transform FindOrCreateRow(Transform _content)
    {
        Transform _found = _content.Find(ROW_NAME);
        if (_found != null)
        {
            return _found;
        }

        GameObject _row = EditorUiFactory.CreateChild(ROW_NAME, _content);
        RectTransform _rect = (RectTransform)_row.transform;
        _rect.pivot = Vector2.zero;
        EditorUiFactory.Place(_rect, Vector2.zero, ROW_POSITION, new Vector2(SLOT_ORDER.Length * (SLOT_SIZE + SLOT_SPACING), SLOT_SIZE));
        HorizontalLayoutGroup _layout = _row.AddComponent<HorizontalLayoutGroup>();
        _layout.spacing = SLOT_SPACING;
        _layout.childAlignment = TextAnchor.LowerLeft;
        _layout.childControlWidth = false;
        _layout.childControlHeight = false;
        _layout.childForceExpandWidth = false;
        _layout.childForceExpandHeight = false;
        return _row.transform;
    }

    private static void SortRow(Transform _row)
    {
        foreach (string _name in SLOT_ORDER)
        {
            Transform _slot = _row.Find(_name);
            if (_slot != null)
            {
                _slot.SetAsLastSibling();
            }
        }
    }

    private static WarpSlotView CreateSlot(Transform _row, TMP_FontAsset _font, Sprite _icon, string _name, string _keyLabel)
    {
        Sprite _roundSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        GameObject _slot = EditorUiFactory.CreateChild(_name, _row);
        RectTransform _slotRect = (RectTransform)_slot.transform;
        _slotRect.pivot = Vector2.zero;
        EditorUiFactory.Place(_slotRect, Vector2.zero, Vector2.zero, new Vector2(SLOT_SIZE, SLOT_SIZE));
        Image _frame = _slot.AddComponent<Image>();
        _frame.sprite = _roundSprite;
        _frame.type = Image.Type.Sliced;
        _frame.color = FRAME_COLOR;
        _frame.raycastTarget = false;

        Image _iconImage = CreateInsetImage("Icon", _slot.transform, _icon, Color.white);
        _iconImage.preserveAspect = true;

        // 덮개: 위에서 시작해 반시계로 채운다. 줄어들면 밝은 부분이 시계 방향으로 넓어진다. Filled는 스프라이트가 있어야 모양대로 잘린다.
        Image _shade = CreateInsetImage("Shade", _slot.transform, _roundSprite, SHADE_COLOR);
        _shade.type = Image.Type.Filled;
        _shade.fillMethod = Image.FillMethod.Radial360;
        _shade.fillOrigin = (int)Image.Origin360.Top;
        _shade.fillClockwise = false;
        _shade.fillAmount = 0f;

        TMP_Text _seconds = EditorUiFactory.CreateText("Seconds", _slot.transform, "0", _font, 40f, TEXT_COLOR, false);
        _seconds.fontStyle = FontStyles.Bold;
        EditorUiFactory.Stretch(_seconds.rectTransform);

        TMP_Text _key = EditorUiFactory.CreateText("Key", _slot.transform, _keyLabel, _font, 26f, KEY_COLOR, false);
        _key.fontStyle = FontStyles.Bold;
        _key.alignment = TextAlignmentOptions.BottomRight;
        FitKey(_key);
        RectTransform _keyRect = _key.rectTransform;
        EditorUiFactory.Stretch(_keyRect);
        _keyRect.offsetMax = new Vector2(-6f, 0f);
        _keyRect.offsetMin = new Vector2(0f, 2f);

        WarpSlotView _view = _slot.AddComponent<WarpSlotView>();
        SerializedObject _serialized = new(_view);
        _serialized.FindProperty("_slot").objectReferenceValue = _slot;
        _serialized.FindProperty("_shadeImage").objectReferenceValue = _shade;
        _serialized.FindProperty("_secondsText").objectReferenceValue = _seconds;
        _serialized.FindProperty("_keyText").objectReferenceValue = _key;
        _serialized.ApplyModifiedPropertiesWithoutUndo();

        _seconds.gameObject.SetActive(false);
        _slot.SetActive(false);
        return _view;
    }

    /// <summary>바꾼 키 이름이 길어도(Backspace) 칸 안 한 줄에 들어가게 줄인다.</summary>
    public static void FitKey(TMP_Text _key)
    {
        _key.textWrappingMode = TextWrappingModes.NoWrap;
        _key.enableAutoSizing = true;
        _key.fontSizeMin = 12f;
        _key.fontSizeMax = 26f;
    }

    private static Image CreateInsetImage(string _name, Transform _parent, Sprite _sprite, Color _color)
    {
        GameObject _object = EditorUiFactory.CreateChild(_name, _parent);
        RectTransform _rect = (RectTransform)_object.transform;
        EditorUiFactory.Stretch(_rect);
        _rect.offsetMin = new Vector2(ICON_INSET, ICON_INSET);
        _rect.offsetMax = new Vector2(-ICON_INSET, -ICON_INSET);
        Image _image = _object.AddComponent<Image>();
        _image.sprite = _sprite;
        _image.color = _color;
        _image.raycastTarget = false;
        return _image;
    }

    private static void DestroyChild(Transform _parent, string _name)
    {
        Transform _child = _parent.Find(_name);
        if (_child != null)
        {
            Object.DestroyImmediate(_child.gameObject);
        }
    }
}
