using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Build Photosensitivity Warning: 열린 TitleScene의 맨 위에 번쩍임 경고 화면을 만들고 TitleLifetimeScope에 연결한다.
// 다시 돌리면 새로 만든다. 씬 저장은 직접 한다. TitleSceneBuilder도 Create를 써서 같은 화면을 넣는다.
public static class PhotosensitivityPanelBuilder
{
    public const string TITLE = "Photosensitivity Warning";
    public const string BODY = "This game contains flashing lights, such as lightning and bright skill effects, that may trigger seizures in people with photosensitive epilepsy. If you feel dizzy or unwell, stop playing right away and see a doctor.";
    public const string HINT = "Press any key to continue";

    private const string ROOT_NAME = "PhotosensitivityPanel";
    private static readonly Color BACKGROUND_COLOR = new(0.02f, 0.03f, 0.02f, 1f);
    private static readonly Color GOLD_COLOR = new(0.95f, 0.78f, 0.4f);
    private static readonly Color TEXT_COLOR = new(0.93f, 0.92f, 0.86f);
    private static readonly Color HINT_COLOR = new(0.93f, 0.92f, 0.86f, 0.6f);

    [MenuItem("REROOT/Build Photosensitivity Warning")]
    public static void Build()
    {
        TitlePanel _title = Object.FindFirstObjectByType<TitlePanel>(FindObjectsInactive.Include);
        TitleLifetimeScope _scope = Object.FindFirstObjectByType<TitleLifetimeScope>(FindObjectsInactive.Include);
        TMP_FontAsset _titleFont = EditorUiFactory.LoadFont(EditorUiFactory.TITLE_FONT_GUID);
        TMP_FontAsset _bodyFont = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        if (_title == null || _scope == null || _titleFont == null || _bodyFont == null)
        {
            Debug.LogError("[번쩍임 경고] TitleScene을 열고 돌린다(메인 화면·LifetimeScope·글꼴 중 없는 것이 있음)");
            return;
        }

        Transform _canvas = _title.transform.parent;
        Transform _old = _canvas.Find(ROOT_NAME);
        if (_old != null)
        {
            Object.DestroyImmediate(_old.gameObject);
        }

        PhotosensitivityPanel _panel = Create(_canvas, _titleFont, _bodyFont);
        SerializedObject _serialized = new(_scope);
        _serialized.FindProperty("_photosensitivityPanel").objectReferenceValue = _panel;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(_scope.gameObject.scene);
        Debug.Log("[번쩍임 경고] 화면을 만들고 TitleLifetimeScope에 연결했다. 씬을 저장한다.");
    }

    /// <summary>캔버스 맨 위에 경고 화면을 만든다(꺼진 채로. PhotosensitivityPresenter가 켠다).</summary>
    public static PhotosensitivityPanel Create(Transform _canvas, TMP_FontAsset _titleFont, TMP_FontAsset _bodyFont)
    {
        GameObject _root = EditorUiFactory.CreateChild(ROOT_NAME, _canvas);
        EditorUiFactory.Stretch((RectTransform)_root.transform);
        _root.transform.SetAsLastSibling();
        Image _background = _root.AddComponent<Image>();
        _background.color = BACKGROUND_COLOR;
        Button _button = _root.AddComponent<Button>();
        _button.targetGraphic = _background;
        _button.transition = Selectable.Transition.None;

        TMP_Text _title = EditorUiFactory.CreateText("Title", _root.transform, TITLE, _titleFont, 60f, GOLD_COLOR, true);
        EditorUiFactory.Place(_title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(1400f, 90f));
        TMP_Text _body = EditorUiFactory.CreateText("Body", _root.transform, BODY, _bodyFont, 36f, TEXT_COLOR, true);
        _body.textWrappingMode = TextWrappingModes.Normal;
        _body.lineSpacing = 20f;
        EditorUiFactory.Place(_body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1160f, 260f));
        TMP_Text _hint = EditorUiFactory.CreateText("Hint", _root.transform, HINT, _bodyFont, 28f, HINT_COLOR, true);
        EditorUiFactory.Place(_hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(900f, 50f));

        PhotosensitivityPanel _panel = _root.AddComponent<PhotosensitivityPanel>();
        SerializedObject _serialized = new(_panel);
        _serialized.FindProperty("_continueButton").objectReferenceValue = _button;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        _root.SetActive(false);
        return _panel;
    }
}
