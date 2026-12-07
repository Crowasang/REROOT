using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 나무 체력바는 쓰지 않는다: 맞아도 보이지 않아야 한다.
public class TreeViewHpBarTests
{
    private GameObject _object;
    private TreeView _view;
    private GameObject _hpBarObject;

    [SetUp]
    public void SetUp()
    {
        _object = new GameObject("TreeViewUnderTest");
        GameObject _visual = new("Visual");
        _visual.transform.SetParent(_object.transform);
        _hpBarObject = new GameObject("HpBar");
        _hpBarObject.transform.SetParent(_object.transform);
        TreeHpBar _hpBar = _hpBarObject.AddComponent<TreeHpBar>();
        GameObject _fill = new("Fill");
        _fill.transform.SetParent(_hpBarObject.transform);
        SerializedObject _barSerialized = new(_hpBar);
        _barSerialized.FindProperty("_fill").objectReferenceValue = _fill.transform;
        _barSerialized.ApplyModifiedPropertiesWithoutUndo();

        _view = _object.AddComponent<TreeView>();
        SerializedObject _serialized = new(_view);
        _serialized.FindProperty("_visual").objectReferenceValue = _visual.transform;
        _serialized.FindProperty("_hpBar").objectReferenceValue = _hpBar;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        _view.ResetView();
    }

    [TearDown]
    public void TearDown()
    {
        // 흔들림 비동기를 먼저 끊는다(지운 뒤에 움직이려다 오류가 나지 않게).
        _view.ResetView();
        Object.DestroyImmediate(_object);
    }

    [Test]
    public void PlayHit_DoesNotShowHpBar()
    {
        _view.PlayHit(0.5f);

        Assert.IsFalse(_hpBarObject.activeSelf);
    }
}
