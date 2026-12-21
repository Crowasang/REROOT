using NUnit.Framework;
using R3;
using TMPro;
using UnityEditor;
using UnityEngine;

// 협동 HUD: 팀 돈은 숫자만 보여 주고, 숫자 길이가 바뀌어도 동전 아이콘이 숫자 바로 앞에 붙는다.
public class CoopHudTests
{
    private sealed class EnglishLocalization : ILocalizationService
    {
        private readonly ReactiveProperty<global::Language> _language = new(global::Language.English);

        public ReadOnlyReactiveProperty<global::Language> Language => _language;

        public void SetLanguage(global::Language _language) => this._language.Value = _language;

        public string Text(string _english) => _english;

        public string Format(string _englishFormat, params object[] _args) => string.Format(_englishFormat, _args);
    }

    private GameObject _object;
    private CoopHud _hud;
    private TMP_Text _moneyText;
    private RectTransform _icon;
    private TMP_Text _bagText;
    private TMP_Text _noticeText;
    private TMP_Text _treesText;
    private RectTransform _treesIcon;

    [SetUp]
    public void SetUp()
    {
        _object = new GameObject("Hud");
        _hud = _object.AddComponent<CoopHud>();
        _moneyText = NewText("Money");
        _icon = new GameObject("Icon", typeof(RectTransform)).GetComponent<RectTransform>();
        _icon.SetParent(_moneyText.transform, false);

        SerializedObject _serialized = new(_hud);
        _serialized.FindProperty("_root").objectReferenceValue = _object;
        _serialized.FindProperty("_moneyText").objectReferenceValue = _moneyText;
        _serialized.FindProperty("_moneyIcon").objectReferenceValue = _icon;
        _serialized.FindProperty("_moneyIconGap").floatValue = 10f;
        _serialized.FindProperty("_bagText").objectReferenceValue = _bagText = NewText("Bag");
        _serialized.FindProperty("_promptText").objectReferenceValue = NewText("Prompt");
        _serialized.FindProperty("_noticeText").objectReferenceValue = _noticeText = NewText("Notice");
        _serialized.FindProperty("_treesText").objectReferenceValue = _treesText = NewText("Trees");
        _treesIcon = new GameObject("TreesIcon", typeof(RectTransform)).GetComponent<RectTransform>();
        _treesIcon.SetParent(_treesText.transform, false);
        _serialized.FindProperty("_treesIcon").objectReferenceValue = _treesIcon;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        _hud.Construct(new EnglishLocalization());
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_object);
    }

    [Test]
    public void SetMoney_ShowsNumberOnly()
    {
        _hud.SetMoney(1500);

        Assert.AreEqual("1,500", _moneyText.text);
    }

    [Test]
    public void SetMoney_LongerNumber_MovesIconFurtherLeft()
    {
        _hud.SetMoney(5);
        float _shortX = _icon.anchoredPosition.x;

        _hud.SetMoney(123456);

        Assert.Less(_icon.anchoredPosition.x, _shortX);
        Assert.AreEqual(-(_moneyText.preferredWidth + 10f), _icon.anchoredPosition.x, 0.01f);
    }

    [Test]
    public void SetBackpack_Full_TurnsBagTextFullColor()
    {
        _hud.SetBackpack(5, 10);
        Color _normal = _bagText.color;

        _hud.SetBackpack(10, 10);

        Assert.AreNotEqual(_normal, _bagText.color);
        Assert.AreEqual(new SerializedObject(_hud).FindProperty("_bagFullColor").colorValue, _bagText.color);
    }

    [Test]
    public void ShowBagFullNotice_ShowsCenterText()
    {
        _noticeText.gameObject.SetActive(false);

        _hud.ShowBagFullNotice();

        Assert.IsTrue(_noticeText.gameObject.activeSelf);
        Assert.AreEqual(CoopHud.BAG_FULL_NOTICE, _noticeText.text);
    }

    [Test]
    public void ShowGateNotice_ShowsRemainingTrees()
    {
        _noticeText.gameObject.SetActive(false);

        _hud.ShowGateNotice(1234);

        Assert.IsTrue(_noticeText.gameObject.activeSelf);
        Assert.AreEqual(string.Format(CoopHud.GATE_NOTICE_FORMAT, ShortNumber.Format(1234)), _noticeText.text);
    }

    [Test]
    public void ShowBagFullNotice_AfterGateNotice_ShowsBagText()
    {
        _hud.ShowGateNotice(10);

        _hud.ShowBagFullNotice();

        Assert.AreEqual(CoopHud.BAG_FULL_NOTICE, _noticeText.text);
    }

    [Test]
    public void GateNotice_HasKoreanEntry()
    {
        LocalizationTable _table = AssetDatabase.LoadAssetAtPath<LocalizationTable>("Assets/_Project/Data/Localization/LocalizationTable_01_Default.asset");

        Assert.IsTrue(_table.TryGetKorean(CoopHud.GATE_NOTICE_FORMAT, out string _korean));
        Assert.IsNotEmpty(_korean);
    }

    [Test]
    public void SetTrees_ShowsFelledOverGoal_Shortened_WithIconBeforeNumber()
    {
        _hud.SetTrees(1234, 1000000);

        Assert.AreEqual("1,234 / 1M", _treesText.text);
        Assert.AreEqual(-(_treesText.preferredWidth + 10f), _treesIcon.anchoredPosition.x, 0.01f);
    }

    [Test]
    public void ShowClearedNotice_ShowsPercent()
    {
        _hud.ShowClearedNotice(20);

        Assert.AreEqual("The forest is 20% cleared", _noticeText.text);
    }

    private TMP_Text NewText(string _name)
    {
        GameObject _child = new(_name);
        _child.transform.SetParent(_object.transform);
        return _child.AddComponent<TextMeshProUGUI>();
    }
}
