using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Build Settings Panel Rows: 공용 설정 창 프리팹(SettingsPanel)의 카드 안을 새로 만든다. 메인 화면과 협동 씬이 이 프리팹을 쓴다.
// 왼쪽에 소리·조작, 오른쪽에 화면·게임을 놓고, 그 위에 덮어 뜨는 키 설정 화면(KeyPanel)도 만든다. 제목·닫기 버튼과 슬라이더 모양(견본 하나)은 있던 것을 쓴다. 다시 불러도 줄이 늘지 않는다.
public static class SettingsPanelBuilder
{
    private const string PANEL_PATH = "Assets/_Project/Prefabs/UI/SettingsPanel.prefab";
    private const string TITLE = "Title";
    private const string CLOSE = "CloseButton";
    private const string SAMPLE_SLIDER = "MusicSlider";

    private static readonly Vector2 CARD_SIZE = new(1420f, 940f);
    private static readonly Vector2 MIDDLE = new(0.5f, 0.5f);
    // 줄의 가운데 x(왼쪽·오른쪽)와 묶음 제목 y(위, 왼쪽 아래, 오른쪽 아래), 줄 간격
    private const float LEFT = -350f;
    private const float RIGHT = 350f;
    private const float TOP = 302f;
    private const float LEFT_BOTTOM = -20f;
    private const float RIGHT_BOTTOM = -82f;
    private const float HEADER_GAP = 66f;
    private const float ROW_GAP = 62f;
    private const float BUTTON_HEIGHT = 50f;
    private const float ROW_WIDTH = 630f;
    private const float CONTROL_WIDTH = 366f;
    private const float BUTTON_GAP = 9f;

    private static readonly (string Text, KeyAction Action)[] KEYS =
    {
        ("Forward", KeyAction.Forward), ("Back", KeyAction.Back), ("Left", KeyAction.Left),
        ("Right", KeyAction.Right), ("Jump", KeyAction.Jump), ("Upgrades", KeyAction.Upgrades),
        ("Chop", KeyAction.Chop), ("Feed Grinder", KeyAction.Interact), ("Clear the Way", KeyAction.GiantAxe),
        ("Cleansing Wave", KeyAction.CleansingWave), ("Forest Map", KeyAction.Map),
    };

    private static readonly Color PROMPT_COLOR = new(0f, 0f, 0f, 0.85f);
    private static readonly Color BUTTON_COLOR = new(0.16f, 0.2f, 0.17f, 1f);
    private static readonly Color GOLD_COLOR = new(0.95f, 0.78f, 0.4f);
    private static readonly Color LINE_COLOR = new(0.95f, 0.78f, 0.4f, 0.25f);
    private static readonly Color TEXT_COLOR = new(0.93f, 0.92f, 0.86f);

    private static TMP_FontAsset _font;
    private static Transform _card;
    private static GameObject _sample;
    private static SerializedObject _panel;

    [MenuItem("REROOT/Build Settings Panel Rows")]
    public static void Build()
    {
        _font = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        if (_font == null)
        {
            Debug.LogError("[설정 창] Nunito 글꼴 에셋을 찾지 못해 만들지 않는다(기본 글꼴은 한글이 안 보인다).");
            return;
        }

        GameObject _root = PrefabUtility.LoadPrefabContents(PANEL_PATH);
        _card = _root.transform.Find("Card");
        _panel = new SerializedObject(_root.GetComponent<SettingsPanel>());
        _sample = _card.Find(SAMPLE_SLIDER).gameObject;
        _sample.name = "Sample";
        foreach (GameObject _old in _card.Cast<Transform>().Select(_child => _child.gameObject).ToArray())
        {
            if (_old != _sample && _old.name != TITLE && _old.name != CLOSE)
            {
                Object.DestroyImmediate(_old);
            }
        }

        ((RectTransform)_card).sizeDelta = CARD_SIZE;
        BuildRows();
        Object.DestroyImmediate(_sample);
        _panel.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(_root, PANEL_PATH);
        PrefabUtility.UnloadPrefabContents(_root);
        Debug.Log("[설정 창] 줄을 새로 만들었다.");
    }

    private static void BuildRows()
    {
        Header("Audio", LEFT, TOP);
        SliderRow("Master Volume", LEFT, Row(TOP, 0), "_masterSlider", "_masterText", 0f, 1f);
        SliderRow("Music", LEFT, Row(TOP, 1), "_musicSlider", "_musicText", 0f, 1f);
        SliderRow("Sound", LEFT, Row(TOP, 2), "_sfxSlider", "_sfxText", 0f, 1f);
        ChoiceRow("Mute in Background", LEFT, Row(TOP, 3), ("On", true, "_muteOnButton"), ("Off", true, "_muteOffButton"));

        Header("Controls", LEFT, LEFT_BOTTOM);
        SliderRow("Mouse Sensitivity", LEFT, Row(LEFT_BOTTOM, 0), "_sensitivitySlider", "_sensitivityText",
            ViewSettingsPolicy.MIN_SENSITIVITY, ViewSettingsPolicy.MAX_SENSITIVITY);
        ChoiceRow("Invert Look", LEFT, Row(LEFT_BOTTOM, 1), ("On", true, "_invertOnButton"), ("Off", true, "_invertOffButton"));
        ChoiceRow("Chopping", LEFT, Row(LEFT_BOTTOM, 2), ("Hold", true, "_chopHoldButton"), ("Click On/Off", true, "_chopToggleButton"));
        ChoiceRow("Keys", LEFT, Row(LEFT_BOTTOM, 3), ("Change Keys", true, "_keysButton"));

        Header("Display", RIGHT, TOP);
        ChoiceRow("Screen Mode", RIGHT, Row(TOP, 0), ("Fullscreen", true, "_fullscreenButton"), ("Windowed", true, "_windowedButton"));
        ChoiceRow("Graphics", RIGHT, Row(TOP, 1), ("Low", true, "_qualityLowButton"), ("Medium", true, "_qualityMediumButton"), ("High", true, "_qualityHighButton"));
        ChoiceRow("Frame Limit", RIGHT, Row(TOP, 2), ("60", false, "_fps60Button"), ("120", false, "_fps120Button"), ("Monitor", true, "_fpsMonitorButton"));
        SliderRow("Field of View", RIGHT, Row(TOP, 3), "_fovSlider", "_fovText", ViewSettingsPolicy.MIN_FOV, ViewSettingsPolicy.MAX_FOV);
        SliderRow("Brightness", RIGHT, Row(TOP, 4), "_brightnessSlider", "_brightnessText", ViewSettingsPolicy.MIN_BRIGHTNESS, ViewSettingsPolicy.MAX_BRIGHTNESS);

        Header("Game", RIGHT, RIGHT_BOTTOM);
        ChoiceRow("Language", RIGHT, Row(RIGHT_BOTTOM, 0), ("English", false, "_englishButton"), ("한국어", false, "_koreanButton"));
        ChoiceRow("Screen Shake", RIGHT, Row(RIGHT_BOTTOM, 1), ("On", true, "_shakeOnButton"), ("Off", true, "_shakeOffButton"));
        Button _reset = EditorUiFactory.CreateButton("ResetButton", _card, "Reset to Defaults", _font, 24f, BUTTON_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_reset.transform, MIDDLE, new Vector2(ControlX(RIGHT), Row(RIGHT_BOTTOM, 2)), new Vector2(CONTROL_WIDTH, BUTTON_HEIGHT));
        Link("_resetButton", _reset);
        Link("_closeButton", _card.Find(CLOSE).GetComponent<Button>());
        BuildKeyPanel();
    }

    // 키 설정 화면: 카드를 통째로 덮고, 조작마다 지금 키가 적힌 버튼을 두 줄로 놓는다.
    private static void BuildKeyPanel()
    {
        const int ROWS = 6;
        const float KEY_TOP = 250f;
        const float KEY_GAP = 84f;
        Transform _settingsCard = _card;
        Image _cover = EditorUiFactory.CreateChild("KeyPanel", _settingsCard).AddComponent<Image>();
        Image _cardImage = _settingsCard.GetComponent<Image>();
        _cover.sprite = _cardImage.sprite;
        _cover.type = _cardImage.type;
        _cover.pixelsPerUnitMultiplier = _cardImage.pixelsPerUnitMultiplier;
        _cover.color = new Color(_cardImage.color.r, _cardImage.color.g, _cardImage.color.b, 1f);
        EditorUiFactory.Stretch(_cover.rectTransform);
        KeyBindingPanel _keyPanel = _cover.gameObject.AddComponent<KeyBindingPanel>();
        SerializedObject _serialized = new(_keyPanel);

        // 줄을 놓는 도우미들이 _card 아래에 만들므로 잠깐 바꿔 둔다.
        _card = _cover.transform;
        TMP_Text _title = EditorUiFactory.CreateText("KeysTitle", _card, "Change Keys", _font, 44f, GOLD_COLOR, true);
        EditorUiFactory.Place(_title.rectTransform, MIDDLE, new Vector2(0f, 385f), new Vector2(900f, 70f));

        SerializedProperty _rows = _serialized.FindProperty("_rows");
        _rows.arraySize = KEYS.Length;
        for (int i = 0; i < KEYS.Length; i++)
        {
            float _x = i < ROWS ? LEFT : RIGHT;
            float _y = KEY_TOP - KEY_GAP * (i % ROWS);
            Label(KEYS[i].Text, _x, _y);
            Button _button = EditorUiFactory.CreateButton(KEYS[i].Text + "Button", _card, string.Empty, _font, 26f, BUTTON_COLOR, TEXT_COLOR, false);
            EditorUiFactory.Place((RectTransform)_button.transform, MIDDLE, new Vector2(ControlX(_x), _y), new Vector2(CONTROL_WIDTH, 58f));
            SerializedProperty _row = _rows.GetArrayElementAtIndex(i);
            _row.FindPropertyRelative("Action").enumValueIndex = (int)KEYS[i].Action;
            _row.FindPropertyRelative("Button").objectReferenceValue = _button;
            _row.FindPropertyRelative("Label").objectReferenceValue = _button.GetComponentInChildren<TMP_Text>();
        }

        Button _reset = EditorUiFactory.CreateButton("ResetKeysButton", _card, "Reset Keys", _font, 28f, BUTTON_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_reset.transform, MIDDLE, new Vector2(-170f, -375f), new Vector2(300f, 70f));
        Button _back = EditorUiFactory.CreateButton("BackButton", _card, "Back", _font, 28f, BUTTON_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_back.transform, MIDDLE, new Vector2(170f, -375f), new Vector2(300f, 70f));

        // 기다리는 동안 화면을 다 덮어 마우스 클릭이 밑의 버튼에 가지 않게 한다.
        Image _prompt = EditorUiFactory.CreateChild("Prompt", _card).AddComponent<Image>();
        _prompt.color = PROMPT_COLOR;
        EditorUiFactory.Place(_prompt.rectTransform, MIDDLE, Vector2.zero, new Vector2(6000f, 4000f));
        TMP_Text _promptText = EditorUiFactory.CreateText("PromptText", _prompt.transform, "Press the new key\nEsc to cancel", _font, 44f, TEXT_COLOR, true);
        EditorUiFactory.Place(_promptText.rectTransform, MIDDLE, Vector2.zero, new Vector2(1000f, 160f));
        _prompt.gameObject.SetActive(false);

        _serialized.FindProperty("_resetButton").objectReferenceValue = _reset;
        _serialized.FindProperty("_backButton").objectReferenceValue = _back;
        _serialized.FindProperty("_prompt").objectReferenceValue = _prompt.gameObject;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        _card = _settingsCard;
        _cover.gameObject.SetActive(false);
        Link("_keyPanel", _keyPanel);
    }

    private static float Row(float _header, int _index) => _header - HEADER_GAP - ROW_GAP * _index;

    private static float ControlX(float _x) => _x + (ROW_WIDTH - CONTROL_WIDTH) * 0.5f;

    // 묶음 제목과 그 밑의 가는 선
    private static void Header(string _text, float _x, float _y)
    {
        TMP_Text _label = EditorUiFactory.CreateText(_text + "Header", _card, _text, _font, 28f, GOLD_COLOR, true);
        _label.alignment = TextAlignmentOptions.Left;
        EditorUiFactory.Place(_label.rectTransform, MIDDLE, new Vector2(_x, _y), new Vector2(ROW_WIDTH, 44f));
        Image _line = EditorUiFactory.CreateChild(_text + "Line", _card).AddComponent<Image>();
        _line.color = LINE_COLOR;
        _line.raycastTarget = false;
        EditorUiFactory.Place(_line.rectTransform, MIDDLE, new Vector2(_x, _y - 25f), new Vector2(ROW_WIDTH, 2f));
    }

    private static void Label(string _text, float _x, float _y)
    {
        float _width = ROW_WIDTH - CONTROL_WIDTH - 10f;
        TMP_Text _label = EditorUiFactory.CreateText(_text + "Label", _card, _text, _font, 28f, TEXT_COLOR, true);
        _label.alignment = TextAlignmentOptions.Left;
        EditorUiFactory.Place(_label.rectTransform, MIDDLE, new Vector2(_x - (ROW_WIDTH - _width) * 0.5f, _y), new Vector2(_width, 50f));
    }

    private static void SliderRow(string _text, float _x, float _y, string _sliderField, string _valueField, float _min, float _max)
    {
        const float VALUE_WIDTH = 76f;
        Label(_text, _x, _y);
        Slider _slider = Object.Instantiate(_sample, _card).GetComponent<Slider>();
        _slider.name = _text + "Slider";
        _slider.minValue = _min;
        _slider.maxValue = _max;
        float _width = CONTROL_WIDTH - VALUE_WIDTH - 10f;
        EditorUiFactory.Place((RectTransform)_slider.transform, MIDDLE, new Vector2(ControlX(_x) - (CONTROL_WIDTH - _width) * 0.5f, _y), new Vector2(_width, 24f));
        TMP_Text _value = EditorUiFactory.CreateText(_text + "Value", _card, string.Empty, _font, 24f, TEXT_COLOR, false);
        _value.alignment = TextAlignmentOptions.Right;
        EditorUiFactory.Place(_value.rectTransform, MIDDLE, new Vector2(ControlX(_x) + (CONTROL_WIDTH - VALUE_WIDTH) * 0.5f, _y), new Vector2(VALUE_WIDTH, 40f));
        Link(_sliderField, _slider);
        Link(_valueField, _value);
    }

    // 이름표 하나와 나란한 고르기 버튼들
    private static void ChoiceRow(string _text, float _x, float _y, params (string Text, bool IsLocalized, string Field)[] _choices)
    {
        Label(_text, _x, _y);
        float _width = (CONTROL_WIDTH - BUTTON_GAP * (_choices.Length - 1)) / _choices.Length;
        for (int i = 0; i < _choices.Length; i++)
        {
            Button _button = EditorUiFactory.CreateButton(_text + _choices[i].Text + "Button", _card, _choices[i].Text, _font, 24f, BUTTON_COLOR, TEXT_COLOR, _choices[i].IsLocalized);
            float _center = ControlX(_x) - CONTROL_WIDTH * 0.5f + _width * 0.5f + i * (_width + BUTTON_GAP);
            EditorUiFactory.Place((RectTransform)_button.transform, MIDDLE, new Vector2(_center, _y), new Vector2(_width, BUTTON_HEIGHT));
            Link(_choices[i].Field, _button);
        }
    }

    private static void Link(string _field, Object _value)
    {
        _panel.FindProperty(_field).objectReferenceValue = _value;
    }
}
