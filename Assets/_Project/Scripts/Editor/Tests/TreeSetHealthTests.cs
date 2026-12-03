using R3;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 연출·이벤트 없이 체력만 맞추는 Trees.SetHealthWithoutEffects(중간 참가 스냅샷용)를 확인한다.
public class TreeSetHealthTests
{
    private GameObject _object;
    private TreeData _data;
    private Trees _tree;
    private int _hitCount;
    private int _felledCount;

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

        _tree.ResetState(_data);
        _hitCount = 0;
        _felledCount = 0;
        _tree.OnHit.Subscribe(_ => _hitCount++);
        _tree.OnFelled.Subscribe(_ => _felledCount++);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_object);
        Object.DestroyImmediate(_data);
    }

    [Test]
    public void 체력이_맞춰지고_이벤트는_없다()
    {
        _tree.SetHealthWithoutEffects(4);

        Assert.AreEqual(4, _tree.CurrentHp);
        Assert.IsFalse(_tree.IsFelled);
        Assert.AreEqual(0, _hitCount);
        Assert.AreEqual(0, _felledCount);
    }

    [Test]
    public void 체력_0이면_쓰러진_상태이고_이벤트는_없다()
    {
        _tree.SetHealthWithoutEffects(0);

        Assert.AreEqual(0, _tree.CurrentHp);
        Assert.IsTrue(_tree.IsFelled);
        Assert.AreEqual(0, _hitCount);
        Assert.AreEqual(0, _felledCount);
    }

    [Test]
    public void 범위를_벗어난_체력은_0과_최대_사이로_자른다()
    {
        _tree.SetHealthWithoutEffects(-5);
        Assert.AreEqual(0, _tree.CurrentHp);

        _tree.ResetState(_data);
        _tree.SetHealthWithoutEffects(999);
        Assert.AreEqual(10, _tree.CurrentHp);
    }

    [Test]
    public void 쓰러짐_연출을_시작하지_않아_콜라이더가_그대로다()
    {
        _tree.SetHealthWithoutEffects(0);

        Assert.IsTrue(_object.GetComponent<Collider>().enabled);
    }
}
