using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Coop/Setup Connect UI: CoopScene의 접속 UI를 맞춘다(여러 번 돌려도 같다).
// 1) HUD 왼쪽 위에 참가 코드 문구를 만들어 CoopHud에 연결한다.
// 2) 접속 화면의 입력 칸을 코드 칸으로 바꾼다(6자, 영문·숫자, 대문자로 보임, 안내 "Join code").
// 3) 접속 화면 왼쪽 위에 메인 화면으로 돌아가는 Back 버튼을 만든다(Join 버튼 모양을 복사).
public static class CoopConnectUiSetup
{
    private const string SCENE_NAME = "CoopScene";
    private const string CODE_TEXT_NAME = "JoinCodeText";
    private const string PLACEHOLDER = "Join code";
    private const string BACK_BUTTON_NAME = "BackButton";
    private const string BACK = "Back";

    [MenuItem("REROOT/Coop/Setup Connect UI")]
    public static void Setup()
    {
        UnityEngine.SceneManagement.Scene _scene = EditorSceneManager.GetActiveScene();
        CoopHud _hud = Object.FindFirstObjectByType<CoopHud>(FindObjectsInactive.Include);
        ConnectPanel _connect = Object.FindFirstObjectByType<ConnectPanel>(FindObjectsInactive.Include);
        if (_scene.name != SCENE_NAME || _hud == null || _connect == null)
        {
            Debug.LogError($"[접속 UI] {SCENE_NAME}을 열고 다시 실행한다(CoopHud·ConnectPanel을 찾지 못함).");
            return;
        }

        if (!SetupHud(_hud) || !SetupInput(_connect) || !SetupBackButton(_connect))
        {
            return;
        }

        EditorSceneManager.MarkSceneDirty(_scene);
        Debug.Log("[접속 UI] HUD 코드 문구, 접속 화면 코드 칸과 Back 버튼을 맞췄다. 씬을 저장한다.");
    }

    private static bool SetupHud(CoopHud _hud)
    {
        SerializedObject _serialized = new(_hud);
        SerializedProperty _codeProperty = _serialized.FindProperty("_joinCodeText");
        if (_codeProperty.objectReferenceValue != null)
        {
            return true;
        }

        GameObject _root = _serialized.FindProperty("_root").objectReferenceValue as GameObject;
        TMP_Text _bagText = _serialized.FindProperty("_bagText").objectReferenceValue as TMP_Text;
        if (_root == null || _bagText == null)
        {
            Debug.LogError("[접속 UI] CoopHud의 _root 또는 _bagText가 비어 있다.");
            return false;
        }

        // 가방 문구와 같은 글꼴·크기·색으로 왼쪽 위에 둔다.
        GameObject _object = new(CODE_TEXT_NAME, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(_object, "Create Join Code Text");
        _object.transform.SetParent(_root.transform, false);
        _object.layer = _root.layer;

        RectTransform _rect = (RectTransform)_object.transform;
        _rect.anchorMin = new Vector2(0f, 1f);
        _rect.anchorMax = new Vector2(0f, 1f);
        _rect.pivot = new Vector2(0f, 1f);
        _rect.anchoredPosition = new Vector2(32f, -24f);
        _rect.sizeDelta = new Vector2(420f, 56f);

        TextMeshProUGUI _text = _object.AddComponent<TextMeshProUGUI>();
        _text.font = _bagText.font;
        _text.fontSharedMaterial = _bagText.fontSharedMaterial;
        _text.fontSize = _bagText.fontSize;
        _text.color = _bagText.color;
        _text.alignment = TextAlignmentOptions.TopLeft;
        _text.raycastTarget = false;
        _text.text = string.Format(CoopHud.JOIN_CODE_FORMAT, "ABC123");

        _codeProperty.objectReferenceValue = _text;
        _serialized.ApplyModifiedProperties();
        return true;
    }

    private static bool SetupInput(ConnectPanel _connect)
    {
        SerializedObject _serialized = new(_connect);
        TMP_InputField _input = _serialized.FindProperty("_codeInput").objectReferenceValue as TMP_InputField;
        if (_input == null)
        {
            Debug.LogError("[접속 UI] ConnectPanel의 _codeInput이 비어 있다.");
            return false;
        }

        Undo.RecordObject(_input, "Setup Join Code Input");
        _input.text = string.Empty;
        _input.characterLimit = JoinCode.LENGTH;
        _input.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;
        EditorUtility.SetDirty(_input);

        // 소문자로 적어도 대문자로 보인다(보내는 값은 JoinCode.Normalize가 대문자로 바꾼다).
        if (_input.textComponent != null)
        {
            Undo.RecordObject(_input.textComponent, "Setup Join Code Input");
            _input.textComponent.fontStyle |= FontStyles.UpperCase;
            EditorUtility.SetDirty(_input.textComponent);
        }

        if (_input.placeholder is TMP_Text _placeholder)
        {
            Undo.RecordObject(_placeholder, "Setup Join Code Input");
            _placeholder.text = PLACEHOLDER;
            EditorUtility.SetDirty(_placeholder);

            // 고정 문구 번역 키도 바꾼다.
            LocalizedText _localized = _placeholder.GetComponent<LocalizedText>();
            if (_localized != null)
            {
                SerializedObject _localizedSerialized = new(_localized);
                _localizedSerialized.FindProperty("_english").stringValue = PLACEHOLDER;
                _localizedSerialized.ApplyModifiedProperties();
            }
        }

        return true;
    }

    private static bool SetupBackButton(ConnectPanel _connect)
    {
        SerializedObject _serialized = new(_connect);
        SerializedProperty _backProperty = _serialized.FindProperty("_backButton");
        if (_backProperty.objectReferenceValue != null)
        {
            return true;
        }

        Button _join = _serialized.FindProperty("_joinButton").objectReferenceValue as Button;
        if (_join == null)
        {
            Debug.LogError("[접속 UI] ConnectPanel의 _joinButton이 비어 있다.");
            return false;
        }

        // Join 버튼을 복사해 같은 모양으로 만들고, 접속 화면 왼쪽 위에 둔다.
        GameObject _object = Object.Instantiate(_join.gameObject, _connect.transform);
        _object.name = BACK_BUTTON_NAME;
        Undo.RegisterCreatedObjectUndo(_object, "Create Back Button");

        RectTransform _rect = (RectTransform)_object.transform;
        _rect.anchorMin = _rect.anchorMax = new Vector2(0f, 1f);
        _rect.pivot = new Vector2(0f, 1f);
        _rect.anchoredPosition = new Vector2(40f, -40f);

        TMP_Text _label = _object.GetComponentInChildren<TMP_Text>(true);
        if (_label != null)
        {
            _label.text = BACK;
            LocalizedText _localized = _label.GetComponent<LocalizedText>();
            if (_localized != null)
            {
                SerializedObject _localizedSerialized = new(_localized);
                _localizedSerialized.FindProperty("_english").stringValue = BACK;
                _localizedSerialized.ApplyModifiedProperties();
            }
        }

        _backProperty.objectReferenceValue = _object.GetComponent<Button>();
        _serialized.ApplyModifiedProperties();
        return true;
    }
}
