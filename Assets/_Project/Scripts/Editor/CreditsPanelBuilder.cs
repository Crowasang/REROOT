using TMPro;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Coop/Build Credits Panel: 엔딩 크레딧 프리팹(CreditsPanel)을 만든다. 다시 돌리면 프리팹을 새로 만든다.
// 지금 열린 씬이 CoopScene이면 크레딧 화면과 건너뛰기 표 오브젝트(CreditsSkipSync)를 씬에 놓고 CoopLifetimeScope에 연결한다
// (이미 연결돼 있으면 건너뛴다). 씬 저장은 직접 한다.
public static class CreditsPanelBuilder
{
    private const string PANEL_PREFAB_PATH = "Assets/_Project/Prefabs/UI/CreditsPanel.prefab";
    private const string SCENE_NAME = "CoopScene";
    // 엔딩 창(28) 바로 아래. 둘이 같이 보일 일은 없다.
    private const int SORTING_ORDER = 27;
    private const float CONTENT_WIDTH = 1500f;

    private static readonly Color SHADE_COLOR = new(0f, 0f, 0f, 0.35f);
    private static readonly Color GOLD_COLOR = new(0.95f, 0.78f, 0.4f);
    private static readonly Color HEADING_COLOR = new(0.78f, 0.86f, 0.62f);
    private static readonly Color TEXT_COLOR = new(0.95f, 0.94f, 0.88f);

    // 줄 종류: 큰 묶음 제목(Section, 번역), 역할 제목(Role, 번역), 이름(Name, 그대로), 인사말(Message, 이름 모양·번역), 저작권·라이선스(Notice, 원문 그대로), 빈칸(Gap)
    private enum Line
    {
        Section,
        Role,
        Name,
        Message,
        Notice,
        Gap,
    }

    // 크레딧 내용(위에서 아래 순서). 이름·저작권 문구를 바꿀 때는 여기만 고치고 메뉴를 다시 돌린다.
    // 라이브러리·글꼴 저작권 줄은 각 LICENSE·OFL 원문 그대로다(바꾸지 않는다). 번역 줄은 LocalizationTable_01_Default에 있다.
    private static readonly (Line _kind, string _text)[] CREDITS =
    {
        (Line.Role, "GAME DIRECTOR"), (Line.Name, "Crowasang"), (Line.Gap, null),
        (Line.Role, "GAME DESIGN"), (Line.Name, "Crowasang"), (Line.Gap, null),
        (Line.Role, "PROGRAMMING"), (Line.Name, "Crowasang"), (Line.Gap, null),
        (Line.Section, "ART & GRAPHICS"),
        (Line.Role, "CHARACTER DESIGN"), (Line.Name, "Crowasang"),
        (Line.Role, "3D MODELING"), (Line.Name, "Crowasang"),
        (Line.Role, "ENVIRONMENT ART"), (Line.Name, "Crowasang"),
        (Line.Role, "ANIMATION"), (Line.Name, "Crowasang"),
        (Line.Role, "UI DESIGN"), (Line.Name, "Crowasang"),
        (Line.Role, "VISUAL EFFECTS"), (Line.Name, "Crowasang"), (Line.Gap, null),
        (Line.Role, "MUSIC & SOUND DESIGN"), (Line.Name, "Crowasang"), (Line.Gap, null),
        (Line.Role, "QUALITY ASSURANCE"), (Line.Name, "Crowasang"), (Line.Gap, null),
        (Line.Role, "ENGINE"), (Line.Name, "Unity"), (Line.Gap, null),
        (Line.Role, "TOOLS"), (Line.Name, "VARCO"), (Line.Name, "Blender"), (Line.Gap, null),
        (Line.Section, "OPEN-SOURCE LIBRARIES"),
        (Line.Notice, "VContainer - Copyright (c) 2020 hadashiA - MIT License"),
        (Line.Notice, "UniTask - Copyright (c) 2019 Yoshifumi Kawai / Cysharp, Inc. - MIT License"),
        (Line.Notice, "R3 - Copyright (c) 2024 Cysharp, Inc. - MIT License"),
        (Line.Notice, "Json.NET - Copyright (c) 2007 James Newton-King - MIT License"),
        (Line.Notice, "DOTween - copyright (c) 2014-2026 Daniele Giardini - Demigiant"),
        (Line.Gap, null),
        (Line.Section, "FONTS"),
        (Line.Notice, "Cinzel - Copyright 2020 The Cinzel Project Authors (https://github.com/NDISCOVER/Cinzel)"),
        (Line.Notice, "Nunito - Copyright 2014 The Nunito Project Authors (https://github.com/googlefonts/nunito)"),
        (Line.Notice, "Noto Sans KR - © 2014-2021 Adobe (http://www.adobe.com/)."),
        (Line.Notice, "Licensed under the SIL Open Font License, Version 1.1"),
        (Line.Gap, null),
        (Line.Role, "SPECIAL THANKS"), (Line.Message, "And you, for playing."),
    };

    [MenuItem("REROOT/Coop/Build Credits Panel")]
    public static void Build()
    {
        TMP_FontAsset _titleFont = EditorUiFactory.LoadFont(EditorUiFactory.TITLE_FONT_GUID);
        TMP_FontAsset _bodyFont = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        if (_titleFont == null || _bodyFont == null)
        {
            Debug.LogError("[크레딧] 글꼴을 찾지 못함");
            return;
        }

        GameObject _root = CreatePanel(_titleFont, _bodyFont);
        PrefabUtility.SaveAsPrefabAsset(_root, PANEL_PREFAB_PATH);
        Object.DestroyImmediate(_root);
        Debug.Log($"[크레딧] 프리팹 저장: {PANEL_PREFAB_PATH}");

        InstallInOpenScene();
    }

    private static GameObject CreatePanel(TMP_FontAsset _titleFont, TMP_FontAsset _bodyFont)
    {
        GameObject _root = new("CreditsPanel", typeof(RectTransform));
        EditorUiFactory.Stretch((RectTransform)_root.transform);
        Canvas _canvas = _root.AddComponent<Canvas>();
        _canvas.overrideSorting = true;
        _canvas.sortingOrder = SORTING_ORDER;
        CreditsView _view = _root.AddComponent<CreditsView>();

        GameObject _window = EditorUiFactory.CreateChild("Window", _root.transform);
        RectTransform _screen = (RectTransform)_window.transform;
        EditorUiFactory.Stretch(_screen);
        Image _shade = _window.AddComponent<Image>();
        _shade.color = SHADE_COLOR;
        _shade.raycastTarget = false;
        CanvasGroup _canvasGroup = _window.AddComponent<CanvasGroup>();
        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.interactable = false;

        GameObject _contentObject = EditorUiFactory.CreateChild("Content", _window.transform);
        RectTransform _content = (RectTransform)_contentObject.transform;
        _content.anchorMin = _content.anchorMax = new Vector2(0.5f, 0.5f);
        _content.pivot = new Vector2(0.5f, 1f);

        float _y = 0f;
        AddCredits(_content, _titleFont, _bodyFont, ref _y);

        // 마지막 인사: 둘째 줄이 화면 가운데에 멈추고(크레딧 끝에 잠시 머묾) 저작권 줄이 그 아래에 보인다.
        _y -= 420f;
        AddLine(_content, "Thanks", "THANK YOU FOR PLAYING", _titleFont, 72f, GOLD_COLOR, true, 100f, ref _y);
        _y -= 10f;
        RectTransform _lastLine = AddLine(_content, "Closing", "The forest remembers you.", _bodyFont, 38f, TEXT_COLOR, true, 60f, ref _y);
        _y -= 110f;
        AddLine(_content, "Copyright", "© 2026 Crowasang", _bodyFont, 26f, HEADING_COLOR, false, 40f, ref _y);
        _content.sizeDelta = new Vector2(CONTENT_WIDTH, -_y);

        TMP_Text _skip = EditorUiFactory.CreateText("SkipText", _window.transform, "ESC to skip 0/1", _bodyFont, 28f, TEXT_COLOR, false);
        _skip.alignment = TextAlignmentOptions.BottomRight;
        RectTransform _skipRect = _skip.rectTransform;
        _skipRect.anchorMin = _skipRect.anchorMax = _skipRect.pivot = new Vector2(1f, 0f);
        _skipRect.anchoredPosition = new Vector2(-48f, 36f);
        _skipRect.sizeDelta = new Vector2(600f, 50f);

        _window.SetActive(false);

        SerializedObject _serialized = new(_view);
        _serialized.FindProperty("_window").objectReferenceValue = _window;
        _serialized.FindProperty("_canvasGroup").objectReferenceValue = _canvasGroup;
        _serialized.FindProperty("_screen").objectReferenceValue = _screen;
        _serialized.FindProperty("_content").objectReferenceValue = _content;
        _serialized.FindProperty("_lastLine").objectReferenceValue = _lastLine;
        _serialized.FindProperty("_skipText").objectReferenceValue = _skip;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _root;
    }

    /// <summary>게임 이름과 크레딧 줄을 _y부터 아래로 놓는다. 메인 화면의 만든 사람들 창(TitleSceneBuilder)도 같은 줄을 쓴다.</summary>
    public static void AddCredits(RectTransform _content, TMP_FontAsset _titleFont, TMP_FontAsset _bodyFont, ref float _y)
    {
        AddLine(_content, "Title", EditorUiFactory.GAME_NAME, _titleFont, 100f, GOLD_COLOR, false, 150f, ref _y);
        _y -= 120f;
        for (int i = 0; i < CREDITS.Length; i++)
        {
            (Line _kind, string _text) = CREDITS[i];
            switch (_kind)
            {
                case Line.Section:
                    _y -= 20f;
                    AddLine(_content, $"Section{i}", _text, _titleFont, 44f, GOLD_COLOR, true, 70f, ref _y);
                    _y -= 16f;
                    break;
                case Line.Role:
                    AddLine(_content, $"Role{i}", _text, _bodyFont, 28f, HEADING_COLOR, true, 42f, ref _y);
                    break;
                case Line.Name:
                    AddLine(_content, $"Name{i}", _text, _bodyFont, 38f, TEXT_COLOR, false, 56f, ref _y);
                    _y -= 14f;
                    break;
                case Line.Message:
                    AddLine(_content, $"Message{i}", _text, _bodyFont, 38f, TEXT_COLOR, true, 56f, ref _y);
                    _y -= 14f;
                    break;
                case Line.Notice:
                    AddLine(_content, $"Notice{i}", _text, _bodyFont, 24f, TEXT_COLOR, false, 38f, ref _y);
                    break;
                default:
                    _y -= 60f;
                    break;
            }
        }
    }

    // 줄 묶음 위쪽에서 _y만큼 내려간 곳에 한 줄을 놓고 _y를 줄 높이만큼 내린다. 줄의 기준점은 가운데.
    private static RectTransform AddLine(RectTransform _content, string _name, string _text, TMP_FontAsset _font, float _size,
        Color _color, bool _localized, float _height, ref float _y)
    {
        TMP_Text _label = EditorUiFactory.CreateText(_name, _content, _text, _font, _size, _color, _localized);
        RectTransform _rect = _label.rectTransform;
        _rect.anchorMin = _rect.anchorMax = new Vector2(0.5f, 1f);
        _rect.pivot = new Vector2(0.5f, 0.5f);
        _rect.sizeDelta = new Vector2(CONTENT_WIDTH, _height);
        _rect.anchoredPosition = new Vector2(0f, _y - _height * 0.5f);
        _y -= _height;
        return _rect;
    }

    private static void InstallInOpenScene()
    {
        UnityEngine.SceneManagement.Scene _scene = EditorSceneManager.GetActiveScene();
        CoopLifetimeScope _scope = Object.FindFirstObjectByType<CoopLifetimeScope>();
        if (_scene.name != SCENE_NAME || _scope == null)
        {
            Debug.Log($"[크레딧] {SCENE_NAME}을 열고 다시 실행하면 씬에도 놓는다.");
            return;
        }

        SerializedObject _scopeSerialized = new(_scope);
        SerializedProperty _viewProperty = _scopeSerialized.FindProperty("_creditsView");
        if (_viewProperty.objectReferenceValue == null)
        {
            CoopHud _hud = Object.FindFirstObjectByType<CoopHud>(FindObjectsInactive.Include);
            Canvas _canvas = _hud != null ? _hud.GetComponentInParent<Canvas>(true).rootCanvas : null;
            if (_canvas == null)
            {
                Debug.LogError("[크레딧] CoopHud가 든 Canvas를 찾지 못함");
                return;
            }

            GameObject _instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PANEL_PREFAB_PATH), _canvas.transform);
            _instance.transform.SetAsLastSibling();
            Undo.RegisterCreatedObjectUndo(_instance, "Install Credits Panel");
            _viewProperty.objectReferenceValue = _instance.GetComponent<CreditsView>();
        }

        SerializedProperty _skipProperty = _scopeSerialized.FindProperty("_creditsSkipSync");
        if (_skipProperty.objectReferenceValue == null)
        {
            GameObject _skipObject = new("CreditsSkipSync");
            _skipObject.AddComponent<NetworkObject>();
            CreditsSkipSync _skipSync = _skipObject.AddComponent<CreditsSkipSync>();
            Undo.RegisterCreatedObjectUndo(_skipObject, "Install Credits Skip Sync");
            _skipProperty.objectReferenceValue = _skipSync;
        }

        _scopeSerialized.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(_scene);
        Debug.Log("[크레딧] CoopScene에 놓고 CoopLifetimeScope에 연결했다. 씬을 저장한다.");
    }
}
