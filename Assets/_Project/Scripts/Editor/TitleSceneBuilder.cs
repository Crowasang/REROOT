using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 메뉴 REROOT/Build Title Scene: 메인 화면 씬(TitleScene)을 새로 만들고 Build Settings 맨 앞에 넣는다.
// 게임 이름, 버튼(Play → 접속 창, Settings → 설정 창, Quit), 설정 창(음악·효과음 볼륨, 언어, 닫기),
// 접속 창(Host, 참가 코드 칸과 Join, 안내 문구, Back). 접속되면 호스트가 협동 씬을 열고 참가자는 따라간다.
// 다시 돌리면 씬을 새로 만든다(손으로 바꾼 것은 사라진다).
public static class TitleSceneBuilder
{
    private const string SCENE_PATH = "Assets/_Project/Scenes/TitleScene.unity";
    private static readonly string[] BUILD_SCENES =
    {
        SCENE_PATH,
        "Assets/_Project/Scenes/CoopScene.unity",
    };

    private static readonly Color BACKGROUND_COLOR = new(0.04f, 0.07f, 0.05f);
    private static readonly Color DIM_COLOR = new(0.02f, 0.03f, 0.02f, 0.82f);
    private static readonly Color CARD_COLOR = new(0.09f, 0.11f, 0.1f, 0.97f);
    private static readonly Color BUTTON_COLOR = new(0.16f, 0.2f, 0.17f, 1f);
    private static readonly Color GOLD_COLOR = new(0.95f, 0.78f, 0.4f);
    private static readonly Color TEXT_COLOR = new(0.93f, 0.92f, 0.86f);
    private static readonly Color SLIDER_BACK_COLOR = new(0.2f, 0.23f, 0.21f);

    private const string SETTINGS_PANEL_PATH = "Assets/_Project/Prefabs/UI/SettingsPanel.prefab";

    [MenuItem("REROOT/Build Title Scene")]
    public static void Build()
    {
        TMP_FontAsset _titleFont = EditorUiFactory.LoadFont(EditorUiFactory.TITLE_FONT_GUID);
        TMP_FontAsset _bodyFont = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        if (_titleFont == null || _bodyFont == null)
        {
            Debug.LogError("[메인 화면] Cinzel·Nunito 글꼴 에셋을 찾지 못해 만들지 않는다(기본 글꼴은 한글이 안 보인다). 글꼴을 먼저 가져온다.");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SCENE_PATH) != null
            && !EditorUtility.DisplayDialog("메인 화면", "TitleScene을 새로 만듭니다. 손으로 바꾼 것은 사라집니다.", "만들기", "취소"))
        {
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        UnityEngine.SceneManagement.Scene _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        CreateEventSystem();
        Canvas _canvas = CreateCanvas();

        TitlePanel _title = CreateTitlePanel(_canvas.transform, _titleFont, _bodyFont);
        SettingsPanel _settings = PlaceSettingsPanel(_canvas.transform);
        ConnectPanel _connect = CreateConnectPanel(_canvas.transform, _titleFont, _bodyFont);
        PhotosensitivityPanel _photosensitivity = PhotosensitivityPanelBuilder.Create(_canvas.transform, _titleFont, _bodyFont);

        GameObject _scopeObject = new("TitleLifetimeScope");
        TitleLifetimeScope _scope = _scopeObject.AddComponent<TitleLifetimeScope>();
        SerializedObject _scopeSerialized = new(_scope);
        _scopeSerialized.FindProperty("_titlePanel").objectReferenceValue = _title;
        _scopeSerialized.FindProperty("_settingsPanel").objectReferenceValue = _settings;
        _scopeSerialized.FindProperty("_connectPanel").objectReferenceValue = _connect;
        _scopeSerialized.FindProperty("_photosensitivityPanel").objectReferenceValue = _photosensitivity;
        _scopeSerialized.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(_scene, SCENE_PATH);
        UpdateBuildSettings();
        Debug.Log($"[메인 화면] {SCENE_PATH}를 만들고 Build Settings 맨 앞에 넣었다.");
    }

    private static void CreateCamera()
    {
        GameObject _object = new("Main Camera") { tag = "MainCamera" };
        Camera _camera = _object.AddComponent<Camera>();
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = BACKGROUND_COLOR;
        _object.AddComponent<AudioListener>();
    }

    private static void CreateEventSystem()
    {
        GameObject _object = new("EventSystem");
        _object.AddComponent<EventSystem>();
        _object.AddComponent<InputSystemUIInputModule>();
    }

    private static Canvas CreateCanvas()
    {
        GameObject _object = new("Canvas", typeof(RectTransform));
        _object.layer = LayerMask.NameToLayer("UI");
        Canvas _canvas = _object.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler _scaler = _object.AddComponent<CanvasScaler>();
        _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        _scaler.referenceResolution = new Vector2(1920f, 1080f);
        _scaler.matchWidthOrHeight = 0.5f;
        _object.AddComponent<GraphicRaycaster>();
        return _canvas;
    }

    private static TitlePanel CreateTitlePanel(Transform _canvas, TMP_FontAsset _titleFont, TMP_FontAsset _bodyFont)
    {
        GameObject _root = EditorUiFactory.CreateChild("TitlePanel", _canvas);
        EditorUiFactory.Stretch((RectTransform)_root.transform);
        _root.AddComponent<Image>().color = BACKGROUND_COLOR;

        KeyArtBuilder.Create(_root.transform, KeyArtBuilder.TITLE_DIM);

        // 게임 이름은 번역하지 않는다.
        TMP_Text _logo = EditorUiFactory.CreateText("Logo", _root.transform, EditorUiFactory.GAME_NAME, _titleFont, 120f, GOLD_COLOR, false);
        EditorUiFactory.Place(_logo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1800f, 200f));
        KeyArtBuilder.MakeReadable(_logo);

        Button _coop = CreateMenuButton("CoopButton", _root.transform, "Play", _bodyFont, 0f);
        Button _settings = CreateMenuButton("SettingsButton", _root.transform, "Settings", _bodyFont, -110f);
        Button _quit = CreateMenuButton("QuitButton", _root.transform, "Quit", _bodyFont, -220f);

        TitlePanel _panel = _root.AddComponent<TitlePanel>();
        SerializedObject _serialized = new(_panel);
        _serialized.FindProperty("_coopButton").objectReferenceValue = _coop;
        _serialized.FindProperty("_settingsButton").objectReferenceValue = _settings;
        _serialized.FindProperty("_quitButton").objectReferenceValue = _quit;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _panel;
    }

    private static Button CreateMenuButton(string _name, Transform _parent, string _text, TMP_FontAsset _font, float _y)
    {
        Button _button = EditorUiFactory.CreateButton(_name, _parent, _text, _font, 38f, BUTTON_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_button.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, _y), new Vector2(440f, 86f));
        return _button;
    }

    // 설정 창은 협동 씬과 같은 공용 프리팹을 놓는다. 처음에는 닫혀 있다.
    private static SettingsPanel PlaceSettingsPanel(Transform _canvas)
    {
        GameObject _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SETTINGS_PANEL_PATH);
        GameObject _root = (GameObject)PrefabUtility.InstantiatePrefab(_prefab, _canvas);
        _root.SetActive(false);
        return _root.GetComponent<SettingsPanel>();
    }

    /// <summary>이미 있는 공용 설정 창 프리팹에 프레임 제한·그래픽 줄을 넣는다(두 씬이 이 프리팹을 쓴다). 다시 불러도 줄이 늘지 않는다.</summary>
    [MenuItem("REROOT/Build Settings Panel Rows")]
    public static void BuildSettingsPanelRows()
    {
        TMP_FontAsset _bodyFont = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        GameObject _root = PrefabUtility.LoadPrefabContents(SETTINGS_PANEL_PATH);
        AddGraphicsRows(_root.GetComponent<SettingsPanel>(), _bodyFont);
        PrefabUtility.SaveAsPrefabAsset(_root, SETTINGS_PANEL_PATH);
        PrefabUtility.UnloadPrefabContents(_root);
        Debug.Log("[설정 창] 프레임 제한·그래픽 줄을 넣었다.");
    }

    // 카드를 키우고 원래 줄(음악·효과음·언어)을 위로 올린 뒤, 그 아래에 프레임 제한·그래픽 줄을 놓는다.
    private static void AddGraphicsRows(SettingsPanel _panel, TMP_FontAsset _font)
    {
        Transform _card = _panel.transform.Find("Card");
        for (int i = _card.childCount - 1; i >= 0; i--)
        {
            GameObject _child = _card.GetChild(i).gameObject;
            if (_child.name.StartsWith("FrameLimit") || _child.name.StartsWith("Graphics"))
            {
                Object.DestroyImmediate(_child);
            }
        }

        ((RectTransform)_card).sizeDelta = new Vector2(840f, 740f);
        MoveRow(_card, 210f, "MusicLabel", "MusicSlider");
        MoveRow(_card, 120f, "SoundLabel", "SoundSlider");
        MoveRow(_card, 30f, "LanguageLabel", "EnglishButton", "KoreanButton");
        Button[] _fps = CreateChoiceRow("FrameLimit", _card, _font, "Frame Limit", -60f, ("60", false), ("120", false), ("Monitor", true));
        Button[] _quality = CreateChoiceRow("Graphics", _card, _font, "Graphics", -150f, ("Low", true), ("Medium", true), ("High", true));

        SerializedObject _serialized = new(_panel);
        _serialized.FindProperty("_fps60Button").objectReferenceValue = _fps[0];
        _serialized.FindProperty("_fps120Button").objectReferenceValue = _fps[1];
        _serialized.FindProperty("_fpsMonitorButton").objectReferenceValue = _fps[2];
        _serialized.FindProperty("_qualityLowButton").objectReferenceValue = _quality[0];
        _serialized.FindProperty("_qualityMediumButton").objectReferenceValue = _quality[1];
        _serialized.FindProperty("_qualityHighButton").objectReferenceValue = _quality[2];
        _serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void MoveRow(Transform _card, float _y, params string[] _names)
    {
        foreach (string _name in _names)
        {
            RectTransform _rect = (RectTransform)_card.Find(_name);
            _rect.anchoredPosition = new Vector2(_rect.anchoredPosition.x, _y);
        }
    }

    // 이름표 하나와 나란한 고르기 버튼들
    private static Button[] CreateChoiceRow(string _name, Transform _parent, TMP_FontAsset _font, string _labelText, float _y, params (string Text, bool IsLocalized)[] _choices)
    {
        TMP_Text _label = EditorUiFactory.CreateText(_name + "Label", _parent, _labelText, _font, 30f, TEXT_COLOR, true);
        _label.alignment = TextAlignmentOptions.Left;
        EditorUiFactory.Place(_label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-210f, _y), new Vector2(240f, 50f));
        Button[] _buttons = new Button[_choices.Length];
        for (int i = 0; i < _choices.Length; i++)
        {
            _buttons[i] = EditorUiFactory.CreateButton(_name + _choices[i].Text + "Button", _parent, _choices[i].Text, _font, 26f, BUTTON_COLOR, TEXT_COLOR, _choices[i].IsLocalized);
            EditorUiFactory.Place((RectTransform)_buttons[i].transform, new Vector2(0.5f, 0.5f), new Vector2(27f + i * 137f, _y), new Vector2(127f, 60f));
        }

        return _buttons;
    }

    private static ConnectPanel CreateConnectPanel(Transform _canvas, TMP_FontAsset _titleFont, TMP_FontAsset _bodyFont)
    {
        GameObject _root = EditorUiFactory.CreateChild("ConnectPanel", _canvas);
        EditorUiFactory.Stretch((RectTransform)_root.transform);
        _root.AddComponent<Image>().color = DIM_COLOR;

        GameObject _card = EditorUiFactory.CreateChild("Card", _root.transform);
        EditorUiFactory.Place((RectTransform)_card.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 560f));
        _card.AddComponent<Image>().color = CARD_COLOR;

        TMP_Text _title = EditorUiFactory.CreateText("Title", _card.transform, "Play", _titleFont, 52f, GOLD_COLOR, true);
        EditorUiFactory.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(600f, 70f));

        // 호스트 버튼 글은 두 개: 세이브가 없으면 Host, 있으면 Continue(ConnectPanel.SetHasSave가 고른다).
        Button _host = EditorUiFactory.CreateButton("HostButton", _card.transform, "Host", _bodyFont, 34f, BUTTON_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_host.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 135f), new Vector2(480f, 76f));
        GameObject _hostLabel = _host.transform.Find("Label").gameObject;
        TMP_Text _continueLabel = EditorUiFactory.CreateText("ContinueLabel", _host.transform, "Continue", _bodyFont, 34f, TEXT_COLOR, true);
        EditorUiFactory.Stretch(_continueLabel.rectTransform);
        _continueLabel.gameObject.SetActive(false);

        Button _newGame = EditorUiFactory.CreateButton("NewGameButton", _card.transform, "New Game", _bodyFont, 34f, BUTTON_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_newGame.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 45f), new Vector2(480f, 76f));
        _newGame.gameObject.SetActive(false);

        TMP_InputField _code = CreateCodeInput(_card.transform, _bodyFont);
        EditorUiFactory.Place((RectTransform)_code.transform, new Vector2(0.5f, 0.5f), new Vector2(-110f, -50f), new Vector2(260f, 76f));
        Button _join = EditorUiFactory.CreateButton("JoinButton", _card.transform, "Join", _bodyFont, 34f, BUTTON_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_join.transform, new Vector2(0.5f, 0.5f), new Vector2(140f, -50f), new Vector2(200f, 76f));

        // 안내 문구는 ConnectPanel이 번역해 넣는다(LocalizedText를 붙이지 않는다).
        TMP_Text _message = EditorUiFactory.CreateText("MessageText", _card.transform, string.Empty, _bodyFont, 28f, GOLD_COLOR, false);
        EditorUiFactory.Place(_message.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -135f), new Vector2(680f, 50f));

        Button _back = EditorUiFactory.CreateButton("BackButton", _card.transform, "Back", _bodyFont, 30f, BUTTON_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_back.transform, new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(260f, 70f));

        // New Game 확인 창(접속 창 위, 처음엔 닫힘)
        GameObject _confirm = EditorUiFactory.CreateChild("NewGameConfirm", _root.transform);
        EditorUiFactory.Stretch((RectTransform)_confirm.transform);
        _confirm.AddComponent<Image>().color = DIM_COLOR;
        GameObject _confirmCard = EditorUiFactory.CreateChild("Card", _confirm.transform);
        EditorUiFactory.Place((RectTransform)_confirmCard.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 260f));
        _confirmCard.AddComponent<Image>().color = CARD_COLOR;
        TMP_Text _confirmTitle = EditorUiFactory.CreateText("Title", _confirmCard.transform, "Really start over?", _titleFont, 40f, GOLD_COLOR, true);
        EditorUiFactory.Place(_confirmTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(620f, 60f));
        Button _confirmStart = EditorUiFactory.CreateButton("StartButton", _confirmCard.transform, "Start", _bodyFont, 30f, BUTTON_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_confirmStart.transform, new Vector2(0.5f, 0f), new Vector2(-130f, 60f), new Vector2(220f, 68f));
        Button _confirmCancel = EditorUiFactory.CreateButton("CancelButton", _confirmCard.transform, "Cancel", _bodyFont, 30f, BUTTON_COLOR, TEXT_COLOR, true);
        EditorUiFactory.Place((RectTransform)_confirmCancel.transform, new Vector2(0.5f, 0f), new Vector2(130f, 60f), new Vector2(220f, 68f));
        _confirm.SetActive(false);

        ConnectPanel _panel = _root.AddComponent<ConnectPanel>();
        SerializedObject _serialized = new(_panel);
        _serialized.FindProperty("_hostButton").objectReferenceValue = _host;
        _serialized.FindProperty("_joinButton").objectReferenceValue = _join;
        _serialized.FindProperty("_backButton").objectReferenceValue = _back;
        _serialized.FindProperty("_codeInput").objectReferenceValue = _code;
        _serialized.FindProperty("_messageText").objectReferenceValue = _message;
        _serialized.FindProperty("_hostLabel").objectReferenceValue = _hostLabel;
        _serialized.FindProperty("_continueLabel").objectReferenceValue = _continueLabel.gameObject;
        _serialized.FindProperty("_newGameButton").objectReferenceValue = _newGame;
        _serialized.FindProperty("_confirmWindow").objectReferenceValue = _confirm;
        _serialized.FindProperty("_confirmStartButton").objectReferenceValue = _confirmStart;
        _serialized.FindProperty("_confirmCancelButton").objectReferenceValue = _confirmCancel;
        _serialized.ApplyModifiedPropertiesWithoutUndo();

        // 처음에는 닫혀 있다(Play가 연다).
        _root.SetActive(false);
        return _panel;
    }

    // 참가 코드 칸: 6자, 영문·숫자만, 소문자로 적어도 대문자로 보인다(보내는 값은 JoinCode.Normalize가 대문자로 바꾼다).
    private static TMP_InputField CreateCodeInput(Transform _parent, TMP_FontAsset _font)
    {
        GameObject _object = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
        _object.name = "CodeInput";
        _object.transform.SetParent(_parent, false);
        _object.GetComponent<Image>().color = SLIDER_BACK_COLOR;

        TMP_InputField _input = _object.GetComponent<TMP_InputField>();
        _input.characterLimit = JoinCode.LENGTH;
        _input.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;
        _input.fontAsset = _font;
        _input.pointSize = 34f;

        TMP_Text _text = _input.textComponent;
        _text.font = _font;
        _text.fontSize = 34f;
        _text.color = TEXT_COLOR;
        _text.alignment = TextAlignmentOptions.Center;
        _text.fontStyle |= FontStyles.UpperCase;

        if (_input.placeholder is TMP_Text _placeholder)
        {
            _placeholder.text = "Join code";
            _placeholder.font = _font;
            _placeholder.fontSize = 30f;
            _placeholder.color = new Color(TEXT_COLOR.r, TEXT_COLOR.g, TEXT_COLOR.b, 0.45f);
            _placeholder.alignment = TextAlignmentOptions.Center;
            _placeholder.fontStyle = FontStyles.Normal;
            _placeholder.gameObject.AddComponent<LocalizedText>();
        }

        return _input;
    }

    // 메인 화면을 맨 앞(게임을 켜면 처음 뜨는 씬)에 두고, 나머지 게임 씬을 뒤에 둔다. 목록에 있던 다른 씬은 그 뒤에 남긴다.
    private static void UpdateBuildSettings()
    {
        List<EditorBuildSettingsScene> _scenes = BUILD_SCENES
            .Where(_path => AssetDatabase.LoadAssetAtPath<SceneAsset>(_path) != null)
            .Select(_path => new EditorBuildSettingsScene(_path, true))
            .ToList();
        _scenes.AddRange(EditorBuildSettings.scenes.Where(_scene => !BUILD_SCENES.Contains(_scene.path)));
        EditorBuildSettings.scenes = _scenes.ToArray();
    }
}
