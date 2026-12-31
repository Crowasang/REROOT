using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

// 가방 밑 목재 회수 막대: 강화를 사기 전에는 숨고, 산 뒤에는 남은 시간만큼 차오른다.
public class CoopHudRecallBarTests
{
    private GameObject _root;
    private CoopHud _hud;
    private GameObject _bar;
    private RectTransform _fill;
    private TMP_Text _bag;

    [SetUp]
    public void SetUp()
    {
        _root = new GameObject("Hud");
        _hud = _root.AddComponent<CoopHud>();
        _bar = new GameObject("Bar", typeof(RectTransform));
        _bar.transform.SetParent(_root.transform);
        _fill = new GameObject("Fill", typeof(RectTransform)).GetComponent<RectTransform>();
        _fill.SetParent(_bar.transform);
        _bag = new GameObject("Bag", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        _bag.transform.SetParent(_root.transform);
        SerializedObject _serialized = new(_hud);
        _serialized.FindProperty("_bagText").objectReferenceValue = _bag;
        _serialized.FindProperty("_recallBar").objectReferenceValue = _bar;
        _serialized.FindProperty("_recallFill").objectReferenceValue = _fill;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_root);
    }

    [Test]
    public void Locked_IsHidden()
    {
        _hud.SetRecallBar(false, 0f);

        Assert.IsFalse(_bar.activeSelf);
    }

    [TestCase("Bag 0/100")]
    [TestCase("Bag 1,000/18,865")]
    public void Unlocked_IsAsWideAsBagText(string _text)
    {
        _bag.text = _text;
        _bar.SetActive(false);

        _hud.SetRecallBar(true, 0.5f);

        Assert.Greater(_bag.preferredWidth, 0f);
        Assert.AreEqual(_bag.preferredWidth, ((RectTransform)_bar.transform).sizeDelta.x, 0.01f);
    }

    [TestCase(0f, 0f)]
    [TestCase(0.4f, 0.4f)]
    [TestCase(1f, 1f)]
    [TestCase(1.5f, 1f)]
    [TestCase(-1f, 0f)]
    public void Unlocked_FillsFromLeft(float _progress, float _expected)
    {
        _bar.SetActive(false);

        _hud.SetRecallBar(true, _progress);

        Assert.IsTrue(_bar.activeSelf);
        Assert.AreEqual(0f, _fill.anchorMin.x, 0.0001f);
        Assert.AreEqual(_expected, _fill.anchorMax.x, 0.0001f);
    }
}
