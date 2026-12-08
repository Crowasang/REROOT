using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 근처 나무 오브젝트(보이기 전용): 숲의 번호·종류·남은 체력으로 맞추고, 맞으면 보이는 체력만 줄인다.
public class TreeBindTests
{
    private GameObject _object;
    private TreeData _data;
    private Trees _tree;

    [SetUp]
    public void SetUp()
    {
        _object = new GameObject("TreeUnderTest");
        BoxCollider _collider = _object.AddComponent<BoxCollider>();

        GameObject _visual = new("Visual");
        _visual.transform.SetParent(_object.transform);
        GameObject _hpBarObject = new("HpBar");
        _hpBarObject.transform.SetParent(_object.transform);
        TreeHpBar _hpBar = _hpBarObject.AddComponent<TreeHpBar>();

        TreeView _view = _object.AddComponent<TreeView>();
        SerializedObject _viewSerialized = new(_view);
        _viewSerialized.FindProperty("_visual").objectReferenceValue = _visual.transform;
        _viewSerialized.FindProperty("_hpBar").objectReferenceValue = _hpBar;
        _viewSerialized.ApplyModifiedPropertiesWithoutUndo();

        _tree = _object.AddComponent<StandardTree>();
        SerializedObject _treeSerialized = new(_tree);
        _treeSerialized.FindProperty("_collider").objectReferenceValue = _collider;
        _treeSerialized.FindProperty("_view").objectReferenceValue = _view;
        _treeSerialized.ApplyModifiedPropertiesWithoutUndo();

        _data = ScriptableObject.CreateInstance<TreeData>();
        SerializedObject _dataSerialized = new(_data);
        _dataSerialized.FindProperty("_maxHp").intValue = 10;
        _dataSerialized.ApplyModifiedPropertiesWithoutUndo();
    }

    [TearDown]
    public void TearDown()
    {
        // 흔들림 비동기를 먼저 끊는다(지운 뒤에 움직이려다 오류가 나지 않게).
        _object.GetComponent<TreeView>().ResetView();
        Object.DestroyImmediate(_object);
        Object.DestroyImmediate(_data);
    }

    [Test]
    public void Bind_SetsIndexDataAndHp()
    {
        _tree.Bind(5, _data, 4);

        Assert.AreEqual(5, _tree.Index);
        Assert.AreSame(_data, _tree.Data);
        Assert.AreEqual(4, _tree.CurrentHp);
        Assert.IsTrue(_object.GetComponent<Collider>().enabled);
    }

    [Test]
    public void Bind_ClampsHpToMax()
    {
        _tree.Bind(1, _data, 999);
        Assert.AreEqual(10, _tree.CurrentHp);

        _tree.Bind(1, _data, -5);
        Assert.AreEqual(0, _tree.CurrentHp);
    }

    // 먼 나무는 나무 체력보다 큰 최대 체력(거리 배율)을 받는다.
    [Test]
    public void Bind_WithMaxHp_UsesGivenMax()
    {
        _tree.Bind(1, _data, 25, 30);
        Assert.AreEqual(25, _tree.CurrentHp);

        _tree.Bind(1, _data, 999, 30);
        Assert.AreEqual(30, _tree.CurrentHp);
    }

    [Test]
    public void PlayHit_ReducesShownHp()
    {
        _tree.Bind(2, _data, 10);

        _tree.PlayHit(3);

        Assert.AreEqual(7, _tree.CurrentHp);
    }
}
