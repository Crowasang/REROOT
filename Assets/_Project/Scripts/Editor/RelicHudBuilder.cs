using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Coop/Build Relic Hud: 열린 CoopScene의 HUD에 씨앗 HUD(RelicHudView)를 만들고 CoopLifetimeScope에 연결한다.
// 씨앗 칸은 골드 아이콘 왼쪽에 붙여 골드 글자 폭을 따라가게 하고, 가운데 알림·첫 안내·날아가는 씨앗 아이콘을 만든다.
// 다시 돌리면 새로 만든다. 씬 저장은 직접 한다.
public static class RelicHudBuilder
{
    private const string ROOT_NAME = "RelicHud";
    private const string SLOT_NAME = "SeedSlotRow";
    private const int FLY_ICON_COUNT = 6;

    private static readonly Color GOLD_COLOR = new(0.95f, 0.78f, 0.4f);
    private static readonly Color TEXT_COLOR = new(0.95f, 0.94f, 0.88f);

    [MenuItem("REROOT/Coop/Build Relic Hud")]
    public static void Build()
    {
        CoopHud _hud = Object.FindFirstObjectByType<CoopHud>(FindObjectsInactive.Include);
        CoopLifetimeScope _scope = Object.FindFirstObjectByType<CoopLifetimeScope>(FindObjectsInactive.Include);
        TMP_FontAsset _font = EditorUiFactory.LoadFont(EditorUiFactory.BODY_FONT_GUID);
        Sprite _seedIcon = AssetDatabase.LoadAssetAtPath<Sprite>(EditorUiFactory.SEED_ICON_PATH);
        if (_hud == null || _scope == null || _font == null || _seedIcon == null)
        {
            Debug.LogError("[씨앗 HUD] CoopScene을 열고 돌린다(HUD·LifetimeScope·글꼴·씨앗 아이콘 중 없는 것이 있음)");
            return;
        }

        SerializedObject _hudSerialized = new(_hud);
        Transform _content = ((GameObject)_hudSerialized.FindProperty("_root").objectReferenceValue).transform;
        RectTransform _moneyIcon = (RectTransform)_hudSerialized.FindProperty("_moneyIcon").objectReferenceValue;
        DestroyChild(_content, ROOT_NAME);
        DestroyChild(_moneyIcon, SLOT_NAME);

        GameObject _root = EditorUiFactory.CreateChild(ROOT_NAME, _content);
        EditorUiFactory.Stretch((RectTransform)_root.transform);

        // 씨앗 칸: [씨앗 아이콘][숫자] 줄을 골드 아이콘 왼쪽에 붙인다(줄은 숫자 폭에 맞춰 왼쪽으로 늘어난다).
        TMP_Text _seedText = EditorUiFactory.CreateIconText("SeedSlot", _moneyIcon, _seedIcon, 40f, "0", _font, 36f, TEXT_COLOR,
            new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30f, 0f), 46f);
        GameObject _slot = _seedText.transform.parent.gameObject;
        RectTransform _seedTarget = (RectTransform)_slot.transform.Find("Icon");

        TMP_Text _found = EditorUiFactory.CreateText("FoundText", _root.transform, RelicHudView.FOUND_FORMAT, _font, 48f, GOLD_COLOR, false);
        _found.fontStyle = FontStyles.Bold;
        EditorUiFactory.Place(_found.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1000f, 70f));

        TMP_Text _hint = EditorUiFactory.CreateText("FirstHint", _root.transform, RelicHudView.FIRST_HINT, _font, 32f, TEXT_COLOR, false);
        EditorUiFactory.Place(_hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(1300f, 50f));

        RectTransform[] _flyIcons = new RectTransform[FLY_ICON_COUNT];
        for (int i = 0; i < FLY_ICON_COUNT; i++)
        {
            GameObject _icon = EditorUiFactory.CreateChild($"FlySeed_{i}", _root.transform);
            RectTransform _rect = (RectTransform)_icon.transform;
            EditorUiFactory.Place(_rect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));
            Image _image = _icon.AddComponent<Image>();
            _image.sprite = _seedIcon;
            _image.preserveAspect = true;
            _image.raycastTarget = false;
            _flyIcons[i] = _rect;
        }

        RelicHudView _view = _root.AddComponent<RelicHudView>();
        SerializedObject _serialized = new(_view);
        _serialized.FindProperty("_seedSlot").objectReferenceValue = _slot;
        _serialized.FindProperty("_seedText").objectReferenceValue = _seedText;
        _serialized.FindProperty("_seedTarget").objectReferenceValue = _seedTarget;
        _serialized.FindProperty("_foundText").objectReferenceValue = _found;
        _serialized.FindProperty("_hintText").objectReferenceValue = _hint;
        SerializedProperty _icons = _serialized.FindProperty("_flyIcons");
        _icons.arraySize = _flyIcons.Length;
        for (int i = 0; i < _flyIcons.Length; i++)
        {
            _icons.GetArrayElementAtIndex(i).objectReferenceValue = _flyIcons[i];
        }

        _serialized.ApplyModifiedPropertiesWithoutUndo();
        _slot.SetActive(false);

        SerializedObject _scopeSerialized = new(_scope);
        _scopeSerialized.FindProperty("_relicHudView").objectReferenceValue = _view;
        _scopeSerialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(_scope.gameObject.scene);
        Debug.Log("[씨앗 HUD] 만들고 CoopLifetimeScope에 연결");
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
