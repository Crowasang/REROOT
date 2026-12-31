using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// 에디터 메뉴가 UI를 코드로 만들 때 쓰는 도우미(협동 강화창, 메인 화면 씬).
// 글꼴은 GUID로 찾는다. TMP 기본 글꼴은 한글이 없으므로, 못 찾으면 null을 돌려 부르는 쪽이 멈추게 한다.
public static class EditorUiFactory
{
    // 제목 글꼴(Cinzel)과 본문 글꼴(Nunito) 에셋
    // 화면에 보이는 게임 이름(메인 화면 제목, 크레딧). 번역하지 않는다. 저장소·코드·메뉴 이름은 REROOT 그대로다.
    public const string GAME_NAME = "The Millionth Tree";
    public const string TITLE_FONT_GUID = "484cd1d7010dcb24696009aa770e2d9b";
    public const string BODY_FONT_GUID = "af39c1714243d0746aef94e3aaa4fba4";
    // 씨앗 수 옆에 붙이는 아이콘(동전·나무 아이콘과 같은 평면 그림, ArtSource/Scripts/ui/make_seed_icon.ps1)
    public const string SEED_ICON_PATH = "Assets/_Project/Art/UI/Icon_03_Seed.png";

    public static TMP_FontAsset LoadFont(string _guid)
    {
        string _path = AssetDatabase.GUIDToAssetPath(_guid);
        return string.IsNullOrEmpty(_path) ? null : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(_path);
    }

    public static GameObject CreateChild(string _name, Transform _parent)
    {
        GameObject _child = new(_name, typeof(RectTransform));
        _child.transform.SetParent(_parent, false);
        return _child;
    }

    /// <summary>글자를 만든다. localized면 LocalizedText를 붙여 처음 글자(영어)를 번역 원문으로 쓴다.</summary>
    public static TMP_Text CreateText(string _name, Transform _parent, string _text, TMP_FontAsset _font, float _size, Color _color, bool _localized)
    {
        GameObject _object = CreateChild(_name, _parent);
        TextMeshProUGUI _label = _object.AddComponent<TextMeshProUGUI>();
        _label.text = _text;
        if (_font != null)
        {
            _label.font = _font;
        }

        _label.fontSize = _size;
        _label.color = _color;
        _label.alignment = TextAlignmentOptions.Center;
        _label.raycastTarget = false;
        if (_localized)
        {
            _object.AddComponent<LocalizedText>();
        }

        return _label;
    }

    /// <summary>배경 이미지와 가운데 글자가 있는 버튼을 만든다.</summary>
    public static Button CreateButton(string _name, Transform _parent, string _text, TMP_FontAsset _font, float _fontSize,
        Color _background, Color _textColor, bool _localized)
    {
        GameObject _object = CreateChild(_name, _parent);
        Image _image = _object.AddComponent<Image>();
        _image.color = _background;
        Button _button = _object.AddComponent<Button>();
        _button.targetGraphic = _image;

        TMP_Text _label = CreateText("Label", _object.transform, _text, _font, _fontSize, _textColor, _localized);
        Stretch(_label.rectTransform);
        CenterOnCaps(_label);
        return _button;
    }

    /// <summary>아이콘 + 글자 한 줄을 만든다. 줄은 글자 폭에 맞춰 늘어나고 pivot 기준(가운데면 가운데)으로 놓인다. 글자를 돌려준다.</summary>
    public static TMP_Text CreateIconText(string _name, Transform _parent, Sprite _icon, float _iconSize, string _text, TMP_FontAsset _font, float _size, Color _color,
        Vector2 _anchor, Vector2 _pivot, Vector2 _position, float _height)
    {
        GameObject _row = CreateChild($"{_name}Row", _parent);
        RectTransform _rowRect = (RectTransform)_row.transform;
        _rowRect.pivot = _pivot;
        Place(_rowRect, _anchor, _position, new Vector2(0f, _height));
        HorizontalLayoutGroup _layout = _row.AddComponent<HorizontalLayoutGroup>();
        _layout.spacing = _iconSize * 0.25f;
        _layout.childAlignment = TextAnchor.MiddleCenter;
        _layout.childControlWidth = true;
        _layout.childControlHeight = true;
        _layout.childForceExpandWidth = false;
        _layout.childForceExpandHeight = false;
        _row.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject _iconObject = CreateChild("Icon", _row.transform);
        Image _image = _iconObject.AddComponent<Image>();
        _image.sprite = _icon;
        _image.preserveAspect = true;
        _image.raycastTarget = false;
        LayoutElement _iconLayout = _iconObject.AddComponent<LayoutElement>();
        _iconLayout.preferredWidth = _iconSize;
        _iconLayout.preferredHeight = _iconSize;

        TMP_Text _label = CreateText(_name, _row.transform, _text, _font, _size, _color, false);
        _label.alignment = TextAlignmentOptions.Midline;
        _label.textWrappingMode = TextWrappingModes.NoWrap;
        return _label;
    }

    /// <summary>글자를 줄 높이가 아니라 큰 글자 높이로 가운데 맞춘다. 줄 높이로 맞추면 한글만 있는 줄이 조금 아래로 처진다.</summary>
    public static void CenterOnCaps(TMP_Text _label)
    {
        _label.verticalAlignment = VerticalAlignmentOptions.Capline;
    }

    public static void Stretch(RectTransform _rect)
    {
        _rect.anchorMin = Vector2.zero;
        _rect.anchorMax = Vector2.one;
        _rect.offsetMin = Vector2.zero;
        _rect.offsetMax = Vector2.zero;
    }

    public static void Place(RectTransform _rect, Vector2 _anchor, Vector2 _position, Vector2 _size)
    {
        _rect.anchorMin = _rect.anchorMax = _anchor;
        _rect.anchoredPosition = _position;
        _rect.sizeDelta = _size;
    }
}
