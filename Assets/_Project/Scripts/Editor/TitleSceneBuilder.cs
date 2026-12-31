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
// 제목 아래 가운데 세로줄 메뉴(저장 요약이 적힌 이어하기, 처음부터, 참가하기, 설정·만든 사람들, 종료), 공용 설정 창,
// 만든 사람들 창, 접속 창(참가 코드, 안내 문구, 처음부터 확인). 접속되면 호스트가 협동 씬을 열고 참가자는 따라간다.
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
    private static readonly Color CARD_COLOR = new(0.09f, 0.11f, 0.1f, 1f);
    private static readonly Color BUTTON_COLOR = new(0.16f, 0.2f, 0.17f, 1f);
    private static readonly Color GOLD_COLOR = new(0.95f, 0.78f, 0.4f);
    private static readonly Color TEXT_COLOR = new(0.93f, 0.92f, 0.86f);
    private static readonly Color SLIDER_BACK_COLOR = new(0.2f, 0.23f, 0.21f);

    private static readonly Color PRIMARY_COLOR = new(0.2f, 0.36f, 0.2f, 1f);
    private static readonly Color BAR_BACK_COLOR = new(0.07f, 0.12f, 0.07f);
    private static readonly Color SUB_TEXT_COLOR = new(0.86f, 0.9f, 0.78f);

    private const float MENU_WIDTH = 460f;
    private const float BUTTON_HEIGHT = 68f;
    private const float MENU_SPACING = 14f;
    private const string ROUND_SPRITE_PATH = "Assets/_Project/Art/UI/UI_RoundRect.png";
    private const string COIN_ICON_PATH = "Assets/_Project/Art/UI/Icon_01_Coin.png";
    private const string SETTINGS_PANEL_PATH = "Assets/_Project/Prefabs/UI/SettingsPanel.prefab";

    [MenuItem("REROOT/Build Title Scene")]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SCENE_PATH) != null
            && !EditorUtility.DisplayDialog("메인 화면", "TitleScene을 새로 만듭니다. 손으로 바꾼 것은 사라집니다.", "만들기", "취소"))
        {
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Rebuild();
    }

    /// <summary>묻지 않고 씬을 새로 만들어 저장한다. 저장 안 한 씬이 열려 있으면 먼저 정리하고 부른다.</summary>
    public static void Rebuild()
    {
        TMP_FontAsset _titleFont = EditorUiFactory.LoadFont(EditorUiFactory.TITLE_FONT_GUID);
        TMP_FontAsset _bodyFont = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        if (_titleFont == null || _bodyFont == null)
        {
            Debug.LogError("[메인 화면] Cinzel·Nunito 글꼴 에셋을 찾지 못해 만들지 않는다(기본 글꼴은 한글이 안 보인다). 글꼴을 먼저 가져온다.");
            return;
        }

        UnityEngine.SceneManagement.Scene _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera();
        CreateEventSystem();
        Canvas _canvas = CreateCanvas();

        TitlePanel _title = CreateTitlePanel(_canvas.transform, _titleFont, _bodyFont);
        SettingsPanel _settings = PlaceSettingsPanel(_canvas.transform);
        TitleCreditsPanel _credits = CreateCreditsPanel(_canvas.transform, _titleFont, _bodyFont);
        ConnectPanel _connect = CreateConnectPanel(_canvas.transform, _titleFont, _bodyFont);
        PhotosensitivityPanel _photosensitivity = PhotosensitivityPanelBuilder.Create(_canvas.transform, _titleFont, _bodyFont);

        GameObject _scopeObject = new("TitleLifetimeScope");
        TitleLifetimeScope _scope = _scopeObject.AddComponent<TitleLifetimeScope>();
        SerializedObject _scopeSerialized = new(_scope);
        _scopeSerialized.FindProperty("_titlePanel").objectReferenceValue = _title;
        _scopeSerialized.FindProperty("_settingsPanel").objectReferenceValue = _settings;
        _scopeSerialized.FindProperty("_creditsPanel").objectReferenceValue = _credits;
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
        EditorUiFactory.Place(_logo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 385f), new Vector2(1800f, 170f));
        KeyArtBuilder.MakeReadable(_logo);

        // 이어하기가 빠지면 나머지 줄이 올라오게 위쪽을 기준으로 쌓는다.
        RectTransform _menu = CreateStack("Menu", _root.transform, MENU_WIDTH, MENU_SPACING);
        _menu.pivot = new Vector2(0.5f, 1f);
        _menu.anchoredPosition = new Vector2(0f, 250f);

        Button _continue = CreateMenuButton("ContinueButton", _menu, "Continue", _bodyFont, PRIMARY_COLOR, 176f);
        RectTransform _continueLabel = (RectTransform)_continue.transform.Find("Label");
        EditorUiFactory.Place(_continueLabel, new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(412f, 44f));
        TMP_Text _felled = EditorUiFactory.CreateText("FelledText", _continue.transform, string.Empty, _bodyFont, 26f, TEXT_COLOR, false);
        EditorUiFactory.Place(_felled.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(412f, 34f));
        EditorUiFactory.CenterOnCaps(_felled);
        RectTransform _progress = CreateProgressBar(_continue.transform);
        TMP_Text _playTime = EditorUiFactory.CreateText("PlayTimeText", _continue.transform, string.Empty, _bodyFont, 22f, SUB_TEXT_COLOR, false);
        EditorUiFactory.Place(_playTime.rectTransform, new Vector2(0f, 0f), new Vector2(130f, 33f), new Vector2(212f, 30f));
        _playTime.alignment = TextAlignmentOptions.Left;
        EditorUiFactory.CenterOnCaps(_playTime);
        // 골드와 씨앗은 숫자가 길어져도 사이가 같게 오른쪽 끝에 붙여 나란히 놓는다.
        Transform _wallet = CreateWalletRow(_continue.transform);
        TMP_Text _money = CreateWalletText("MoneyText", _wallet, COIN_ICON_PATH, _bodyFont);
        TMP_Text _seeds = CreateWalletText("SeedText", _wallet, EditorUiFactory.SEED_ICON_PATH, _bodyFont);

        Button _newGame = CreateMenuButton("NewGameButton", _menu, "New Game", _bodyFont, BUTTON_COLOR, BUTTON_HEIGHT);
        Button _join = CreateMenuButton("JoinGameButton", _menu, "Join Game", _bodyFont, BUTTON_COLOR, BUTTON_HEIGHT);
        GameObject _pair = EditorUiFactory.CreateChild("SettingsRow", _menu);
        SetHeight(_pair, BUTTON_HEIGHT);
        HorizontalLayoutGroup _pairLayout = _pair.AddComponent<HorizontalLayoutGroup>();
        _pairLayout.spacing = MENU_SPACING;
        _pairLayout.childControlWidth = _pairLayout.childControlHeight = true;
        Button _settings = CreateMenuButton("SettingsButton", _pair.transform, "Settings", _bodyFont, BUTTON_COLOR, BUTTON_HEIGHT);
        Button _credits = CreateMenuButton("CreditsButton", _pair.transform, "Credits", _bodyFont, BUTTON_COLOR, BUTTON_HEIGHT);
        Button _quit = CreateMenuButton("QuitButton", _menu, "Quit", _bodyFont, BUTTON_COLOR, BUTTON_HEIGHT);

        TMP_Text _version = EditorUiFactory.CreateText("VersionText", _root.transform, string.Empty, _bodyFont, 22f, SUB_TEXT_COLOR, false);
        EditorUiFactory.Place(_version.rectTransform, new Vector2(1f, 0f), new Vector2(-120f, 30f), new Vector2(200f, 30f));
        _version.alignment = TextAlignmentOptions.Right;

        TitlePanel _panel = _root.AddComponent<TitlePanel>();
        SerializedObject _serialized = new(_panel);
        _serialized.FindProperty("_continueButton").objectReferenceValue = _continue;
        _serialized.FindProperty("_newGameButton").objectReferenceValue = _newGame;
        _serialized.FindProperty("_joinButton").objectReferenceValue = _join;
        _serialized.FindProperty("_settingsButton").objectReferenceValue = _settings;
        _serialized.FindProperty("_creditsButton").objectReferenceValue = _credits;
        _serialized.FindProperty("_quitButton").objectReferenceValue = _quit;
        _serialized.FindProperty("_felledText").objectReferenceValue = _felled;
        _serialized.FindProperty("_playTimeText").objectReferenceValue = _playTime;
        _serialized.FindProperty("_moneyText").objectReferenceValue = _money;
        _serialized.FindProperty("_seedText").objectReferenceValue = _seeds;
        _serialized.FindProperty("_progressFill").objectReferenceValue = _progress;
        _serialized.FindProperty("_versionText").objectReferenceValue = _version;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _panel;
    }

    private static Transform CreateWalletRow(Transform _parent)
    {
        GameObject _row = EditorUiFactory.CreateChild("Wallet", _parent);
        RectTransform _rect = (RectTransform)_row.transform;
        _rect.pivot = new Vector2(1f, 0.5f);
        EditorUiFactory.Place(_rect, new Vector2(1f, 0f), new Vector2(-24f, 33f), new Vector2(0f, 30f));
        HorizontalLayoutGroup _layout = _row.AddComponent<HorizontalLayoutGroup>();
        _layout.spacing = 18f;
        _layout.childAlignment = TextAnchor.MiddleRight;
        _layout.childControlWidth = _layout.childControlHeight = true;
        _layout.childForceExpandWidth = _layout.childForceExpandHeight = false;
        _row.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        return _row.transform;
    }

    private static TMP_Text CreateWalletText(string _name, Transform _row, string _iconPath, TMP_FontAsset _font)
    {
        TMP_Text _text = EditorUiFactory.CreateIconText(_name, _row, LoadSprite(_iconPath), 24f, "0", _font, 22f, SUB_TEXT_COLOR,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, 30f);
        // 크기는 바깥 줄이 정한다.
        Object.DestroyImmediate(_text.transform.parent.GetComponent<ContentSizeFitter>());
        return _text;
    }

    private static Button CreateMenuButton(string _name, Transform _parent, string _text, TMP_FontAsset _font, Color _color, float _height)
    {
        Button _button = CreateRoundButton(_name, _parent, _text, _font, 34f, _color);
        SetHeight(_button.gameObject, _height);
        return _button;
    }

    // 모서리가 둥근 버튼. 평소에는 살짝 어둡고, 마우스를 올리면 밝아진다.
    private static Button CreateRoundButton(string _name, Transform _parent, string _text, TMP_FontAsset _font, float _fontSize, Color _color)
    {
        Button _button = EditorUiFactory.CreateButton(_name, _parent, _text, _font, _fontSize, _color * 1.25f, TEXT_COLOR, true);
        MakeRound(_button.GetComponent<Image>());
        ColorBlock _colors = _button.colors;
        _colors.normalColor = _colors.selectedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        _colors.highlightedColor = Color.white;
        _colors.pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        _button.colors = _colors;
        return _button;
    }

    private static void MakeRound(Image _image)
    {
        _image.sprite = LoadSprite(ROUND_SPRITE_PATH);
        _image.type = Image.Type.Sliced;
        _image.color = new Color(_image.color.r, _image.color.g, _image.color.b, 1f);
    }

    private static Sprite LoadSprite(string _path) => AssetDatabase.LoadAssetAtPath<Sprite>(_path);

    // 자식을 위에서 아래로 쌓고, 보이는 자식만큼 높이가 맞춰지는 칸
    private static RectTransform CreateStack(string _name, Transform _parent, float _width, float _spacing)
    {
        GameObject _object = EditorUiFactory.CreateChild(_name, _parent);
        RectTransform _rect = (RectTransform)_object.transform;
        EditorUiFactory.Place(_rect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(_width, 0f));
        VerticalLayoutGroup _layout = _object.AddComponent<VerticalLayoutGroup>();
        _layout.spacing = _spacing;
        _layout.childControlWidth = _layout.childControlHeight = true;
        _layout.childForceExpandHeight = false;
        _object.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return _rect;
    }

    private static void SetHeight(GameObject _object, float _height)
    {
        LayoutElement _element = _object.AddComponent<LayoutElement>();
        _element.minHeight = _element.preferredHeight = _height;
    }

    private static RectTransform CreateProgressBar(Transform _parent)
    {
        GameObject _back = EditorUiFactory.CreateChild("ProgressBar", _parent);
        EditorUiFactory.Place((RectTransform)_back.transform, new Vector2(0.5f, 1f), new Vector2(0f, -111f), new Vector2(412f, 12f));
        Image _backImage = _back.AddComponent<Image>();
        _backImage.color = BAR_BACK_COLOR;
        _backImage.raycastTarget = false;
        GameObject _fill = EditorUiFactory.CreateChild("Fill", _back.transform);
        RectTransform _fillRect = (RectTransform)_fill.transform;
        EditorUiFactory.Stretch(_fillRect);
        Image _fillImage = _fill.AddComponent<Image>();
        _fillImage.color = GOLD_COLOR;
        _fillImage.raycastTarget = false;
        return _fillRect;
    }

    // 설정 창은 협동 씬과 같은 공용 프리팹을 놓는다. 처음에는 닫혀 있다.
    private static SettingsPanel PlaceSettingsPanel(Transform _canvas)
    {
        GameObject _prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SETTINGS_PANEL_PATH);
        GameObject _root = (GameObject)PrefabUtility.InstantiatePrefab(_prefab, _canvas);
        _root.SetActive(false);
        return _root.GetComponent<SettingsPanel>();
    }

    // 만든 사람들 창: 엔딩 크레딧과 같은 줄을 굴려 본다. 처음에는 닫혀 있다.
    private static TitleCreditsPanel CreateCreditsPanel(Transform _canvas, TMP_FontAsset _titleFont, TMP_FontAsset _bodyFont)
    {
        GameObject _root = CreateDim("CreditsPanel", _canvas);
        GameObject _card = EditorUiFactory.CreateChild("Card", _root.transform);
        EditorUiFactory.Place((RectTransform)_card.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1280f, 900f));
        Image _cardImage = _card.AddComponent<Image>();
        _cardImage.color = CARD_COLOR;
        MakeRound(_cardImage);

        // 투명한 이미지가 마우스 휠과 끌기를 받는다.
        GameObject _viewport = EditorUiFactory.CreateChild("Viewport", _card.transform);
        RectTransform _viewportRect = (RectTransform)_viewport.transform;
        EditorUiFactory.Stretch(_viewportRect);
        _viewportRect.offsetMin = new Vector2(30f, 120f);
        _viewportRect.offsetMax = new Vector2(-30f, -30f);
        _viewport.AddComponent<Image>().color = Color.clear;
        _viewport.AddComponent<RectMask2D>();

        RectTransform _content = (RectTransform)EditorUiFactory.CreateChild("Content", _viewport.transform).transform;
        _content.anchorMin = _content.anchorMax = _content.pivot = new Vector2(0.5f, 1f);
        float _y = -20f;
        CreditsPanelBuilder.AddCredits(_content, _titleFont, _bodyFont, ref _y);
        _content.sizeDelta = new Vector2(1200f, 40f - _y);
        _content.anchoredPosition = Vector2.zero;

        ScrollRect _scroll = _card.AddComponent<ScrollRect>();
        _scroll.viewport = _viewportRect;
        _scroll.content = _content;
        _scroll.horizontal = false;
        _scroll.movementType = ScrollRect.MovementType.Clamped;
        _scroll.scrollSensitivity = 50f;

        Button _close = CreateRoundButton("CloseButton", _card.transform, "Close", _bodyFont, 30f, BUTTON_COLOR);
        EditorUiFactory.Place((RectTransform)_close.transform, new Vector2(0.5f, 0f), new Vector2(0f, 62f), new Vector2(260f, 68f));

        TitleCreditsPanel _panel = _root.AddComponent<TitleCreditsPanel>();
        SerializedObject _serialized = new(_panel);
        _serialized.FindProperty("_closeButton").objectReferenceValue = _close;
        _serialized.FindProperty("_scroll").objectReferenceValue = _scroll;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        _root.SetActive(false);
        return _panel;
    }

    private static GameObject CreateDim(string _name, Transform _parent)
    {
        GameObject _root = EditorUiFactory.CreateChild(_name, _parent);
        EditorUiFactory.Stretch((RectTransform)_root.transform);
        _root.AddComponent<Image>().color = DIM_COLOR;
        return _root;
    }

    // 내용만큼 높이가 맞춰지는 창
    private static RectTransform CreateFittedCard(string _name, Transform _parent, float _width)
    {
        RectTransform _card = CreateStack(_name, _parent, _width, 24f);
        VerticalLayoutGroup _layout = _card.GetComponent<VerticalLayoutGroup>();
        _layout.padding = new RectOffset(50, 50, 44, 40);
        _layout.childAlignment = TextAnchor.UpperCenter;
        Image _image = _card.gameObject.AddComponent<Image>();
        _image.color = CARD_COLOR;
        MakeRound(_image);
        return _card;
    }

    // 가운데 정렬한 버튼 줄
    private static Transform CreateButtonRow(string _name, Transform _parent, float _height)
    {
        GameObject _row = EditorUiFactory.CreateChild(_name, _parent);
        SetHeight(_row, _height);
        HorizontalLayoutGroup _layout = _row.AddComponent<HorizontalLayoutGroup>();
        _layout.spacing = 20f;
        _layout.childAlignment = TextAnchor.MiddleCenter;
        _layout.childControlWidth = _layout.childControlHeight = true;
        _layout.childForceExpandWidth = false;
        return _row.transform;
    }

    private static void SetWidth(Component _component, float _width)
    {
        if (!_component.TryGetComponent(out LayoutElement _element))
        {
            _element = _component.gameObject.AddComponent<LayoutElement>();
        }

        _element.minWidth = _element.preferredWidth = _width;
    }

    private static ConnectPanel CreateConnectPanel(Transform _canvas, TMP_FontAsset _titleFont, TMP_FontAsset _bodyFont)
    {
        GameObject _root = CreateDim("ConnectPanel", _canvas);

        RectTransform _card = CreateFittedCard("Card", _root.transform, 720f);
        RectTransform _joinGroup = CreateStack("JoinGroup", _card, 620f, 28f);
        TMP_Text _title = EditorUiFactory.CreateText("Title", _joinGroup, "Join Game", _titleFont, 46f, GOLD_COLOR, true);
        SetHeight(_title.gameObject, 60f);
        Transform _codeRow = CreateButtonRow("CodeRow", _joinGroup, 76f);
        TMP_InputField _code = CreateCodeInput(_codeRow, _bodyFont);
        SetWidth(_code, 260f);
        Button _join = CreateRoundButton("JoinButton", _codeRow, "Join", _bodyFont, 34f, PRIMARY_COLOR);
        SetWidth(_join, 240f);

        // 안내 문구는 ConnectPanel이 번역해 넣는다(LocalizedText를 붙이지 않는다).
        TMP_Text _message = EditorUiFactory.CreateText("MessageText", _card, string.Empty, _bodyFont, 30f, GOLD_COLOR, false);
        _message.textWrappingMode = TextWrappingModes.Normal;
        _message.gameObject.AddComponent<LayoutElement>().minHeight = 50f;

        Transform _backRow = CreateButtonRow("BackRow", _card, 68f);
        Button _back = CreateRoundButton("BackButton", _backRow, "Back", _bodyFont, 30f, BUTTON_COLOR);
        SetWidth(_back, 240f);

        // 처음부터 확인 창(같은 자리, 처음엔 닫힘)
        RectTransform _confirm = CreateFittedCard("NewGameConfirm", _root.transform, 720f);
        TMP_Text _confirmTitle = EditorUiFactory.CreateText("Title", _confirm, "Really start over?", _titleFont, 42f, GOLD_COLOR, true);
        SetHeight(_confirmTitle.gameObject, 60f);
        TMP_Text _confirmBody = EditorUiFactory.CreateText("Body", _confirm, "Your saved forest will be deleted.", _bodyFont, 28f, TEXT_COLOR, true);
        SetHeight(_confirmBody.gameObject, 40f);
        Transform _confirmRow = CreateButtonRow("Buttons", _confirm, 68f);
        Button _confirmStart = CreateRoundButton("StartButton", _confirmRow, "Start", _bodyFont, 30f, BUTTON_COLOR);
        SetWidth(_confirmStart, 220f);
        Button _confirmCancel = CreateRoundButton("CancelButton", _confirmRow, "Cancel", _bodyFont, 30f, BUTTON_COLOR);
        SetWidth(_confirmCancel, 220f);
        _confirm.gameObject.SetActive(false);

        ConnectPanel _panel = _root.AddComponent<ConnectPanel>();
        SerializedObject _serialized = new(_panel);
        _serialized.FindProperty("_card").objectReferenceValue = _card.gameObject;
        _serialized.FindProperty("_joinGroup").objectReferenceValue = _joinGroup.gameObject;
        _serialized.FindProperty("_joinButton").objectReferenceValue = _join;
        _serialized.FindProperty("_backButton").objectReferenceValue = _back;
        _serialized.FindProperty("_codeInput").objectReferenceValue = _code;
        _serialized.FindProperty("_messageText").objectReferenceValue = _message;
        _serialized.FindProperty("_confirmWindow").objectReferenceValue = _confirm.gameObject;
        _serialized.FindProperty("_confirmStartButton").objectReferenceValue = _confirmStart;
        _serialized.FindProperty("_confirmCancelButton").objectReferenceValue = _confirmCancel;
        _serialized.ApplyModifiedPropertiesWithoutUndo();

        // 처음에는 닫혀 있다(ConnectPresenter가 연다).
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
