using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 REROOT/Coop/Build Recall Bar: 열린 CoopScene의 HUD에 가방 글자 밑 목재 회수 막대를 만들고 CoopHud에 연결한다.
// 다시 돌리면 새로 만든다. 씬 저장은 직접 한다.
public static class RecallBarBuilder
{
    private const string NAME = "RecallBar";
    // 시작 폭. 게임에서는 가방 글자 폭을 따라간다(CoopHud).
    private const float WIDTH = 220f;
    private const float HEIGHT = 6f;
    // 가방 글자 상자 아래쪽 끝에서 살짝 내려온 자리
    private const float DROP = 8f;

    private static readonly Color TRACK_COLOR = new(0f, 0f, 0f, 0.35f);
    private static readonly Color FILL_COLOR = new(0.55f, 0.86f, 0.52f, 0.95f);

    [MenuItem("REROOT/Coop/Build Recall Bar")]
    public static void Build()
    {
        CoopHud _hud = Object.FindFirstObjectByType<CoopHud>(FindObjectsInactive.Include);
        if (_hud == null)
        {
            Debug.LogError("[회수 막대] CoopScene을 열고 돌린다(HUD가 없음)");
            return;
        }

        SerializedObject _serialized = new(_hud);
        RectTransform _bag = ((TMP_Text)_serialized.FindProperty("_bagText").objectReferenceValue).rectTransform;
        Transform _old = _bag.parent.Find(NAME);
        if (_old != null)
        {
            Object.DestroyImmediate(_old.gameObject);
        }

        GameObject _bar = EditorUiFactory.CreateChild(NAME, _bag.parent);
        RectTransform _rect = (RectTransform)_bar.transform;
        _rect.anchorMin = _rect.anchorMax = _rect.pivot = new Vector2(1f, 0f);
        _rect.anchoredPosition = _bag.anchoredPosition + Vector2.down * DROP;
        _rect.sizeDelta = new Vector2(WIDTH, HEIGHT);
        // 계속 움직이므로 따로 캔버스를 둔다. 그래야 막대가 바뀔 때 HUD 글자까지 다시 그리지 않는다.
        _bar.AddComponent<Canvas>();
        AddImage(_bar, TRACK_COLOR);

        GameObject _fill = EditorUiFactory.CreateChild("Fill", _bar.transform);
        EditorUiFactory.Stretch((RectTransform)_fill.transform);
        AddImage(_fill, FILL_COLOR);

        _serialized.FindProperty("_recallBar").objectReferenceValue = _bar;
        _serialized.FindProperty("_recallFill").objectReferenceValue = _fill.transform;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        _bar.SetActive(false);
        EditorSceneManager.MarkSceneDirty(_hud.gameObject.scene);
        Debug.Log("[회수 막대] 만들고 CoopHud에 연결");
    }

    private static void AddImage(GameObject _object, Color _color)
    {
        Image _image = _object.AddComponent<Image>();
        _image.color = _color;
        _image.raycastTarget = false;
    }
}
