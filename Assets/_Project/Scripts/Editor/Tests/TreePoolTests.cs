using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 같은 프리팹(모델)을 스테이지마다 다른 TreeData(체력·보상)로 꺼낼 수 있는지 확인한다.
public class TreePoolTests
{
    private GameObject _prefabObject;
    private GameObject _root;
    private TreeData _weakData;
    private TreeData _strongData;
    private TreePool _pool;

    [SetUp]
    public void SetUp()
    {
        _prefabObject = CreateTreePrefab();
        _weakData = CreateData(10, 5, _prefabObject.GetComponent<Trees>());
        _strongData = CreateData(500, 40, _prefabObject.GetComponent<Trees>());
        _root = new GameObject("TreeRoot");
        _pool = new TreePool(_root.transform, 4, 8, null);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_root);
        Object.DestroyImmediate(_prefabObject);
        Object.DestroyImmediate(_weakData);
        Object.DestroyImmediate(_strongData);
    }

    [Test]
    public void Get_넘긴_데이터의_체력과_보상을_쓴다()
    {
        Trees _tree = _pool.Get(_strongData);

        Assert.AreSame(_strongData, _tree.Data);
        Assert.AreEqual(500, _tree.CurrentHp);
        Assert.AreEqual(40, _tree.Data.Reward);
    }

    [Test]
    public void Get_같은_프리팹이라도_데이터마다_체력이_다르다()
    {
        Trees _weak = _pool.Get(_weakData);
        Trees _strong = _pool.Get(_strongData);

        Assert.AreEqual(10, _weak.CurrentHp);
        Assert.AreEqual(500, _strong.CurrentHp);
    }

    [Test]
    public void Get_풀에_돌려준_나무를_다른_데이터로_다시_꺼내면_새_데이터를_쓴다()
    {
        Trees _tree = _pool.Get(_weakData);
        _pool.Release(_tree);

        Trees _reused = _pool.Get(_strongData);

        Assert.AreSame(_tree, _reused);
        Assert.AreSame(_strongData, _reused.Data);
        Assert.AreEqual(500, _reused.CurrentHp);
    }

    private static GameObject CreateTreePrefab()
    {
        GameObject _object = new("TreePrefab");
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

        StandardTree _tree = _object.AddComponent<StandardTree>();
        SerializedObject _treeSerialized = new(_tree);
        _treeSerialized.FindProperty("_collider").objectReferenceValue = _collider;
        _treeSerialized.FindProperty("_view").objectReferenceValue = _view;
        _treeSerialized.ApplyModifiedPropertiesWithoutUndo();
        return _object;
    }

    private static TreeData CreateData(int _maxHp, int _reward, Trees _prefab)
    {
        TreeData _data = ScriptableObject.CreateInstance<TreeData>();
        SerializedObject _serialized = new(_data);
        _serialized.FindProperty("_maxHp").intValue = _maxHp;
        _serialized.FindProperty("_reward").intValue = _reward;
        _serialized.FindProperty("_prefab").objectReferenceValue = _prefab;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        return _data;
    }
}
