using NUnit.Framework;
using UnityEngine;

// 길을 막는 나무 풀: 나무 종류마다 따로 돌려 쓰고, 모습은 ForestInstanceRenderer가 그리므로 렌더러는 만들지 않는다.
public class TreePoolTests
{
    private GameObject _willow;
    private GameObject _birch;
    private GameObject _root;
    private TreePool _pool;

    [SetUp]
    public void SetUp()
    {
        _willow = CreateTreePrefab("Willow");
        _birch = CreateTreePrefab("Birch");
        _root = new GameObject("TreeRoot");
        _pool = new TreePool(_root.transform, 4, 8);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_root);
        Object.DestroyImmediate(_willow);
        Object.DestroyImmediate(_birch);
    }

    [Test]
    public void Get_프리팹과_같은_캡슐만_있고_렌더러는_없다()
    {
        CapsuleCollider _source = _willow.GetComponent<CapsuleCollider>();
        _source.radius = 0.3f;
        _source.height = 2f;
        _source.center = Vector3.up;

        CapsuleCollider _tree = _pool.Get(_willow.GetComponent<Trees>());

        Assert.IsTrue(_tree.enabled);
        Assert.AreEqual((0.3f, 2f, Vector3.up), (_tree.radius, _tree.height, _tree.center));
        Assert.IsNull(_tree.GetComponentInChildren<Renderer>());
    }

    [Test]
    public void Get_풀에_돌려준_나무를_다시_쓴다()
    {
        CapsuleCollider _tree = _pool.Get(_willow.GetComponent<Trees>());
        _pool.Release(_tree);
        Assert.IsFalse(_tree.enabled);

        Assert.AreSame(_tree, _pool.Get(_willow.GetComponent<Trees>()));
        Assert.IsTrue(_tree.enabled);
    }

    [Test]
    public void Get_다른_종류는_다른_풀에서_나온다()
    {
        CapsuleCollider _tree = _pool.Get(_willow.GetComponent<Trees>());
        _pool.Release(_tree);

        Assert.AreNotSame(_tree, _pool.Get(_birch.GetComponent<Trees>()));
    }

    private static GameObject CreateTreePrefab(string _name)
    {
        GameObject _object = new(_name);
        _object.AddComponent<CapsuleCollider>();
        _object.AddComponent<StandardTree>();
        GameObject _visual = new("Visual");
        _visual.transform.SetParent(_object.transform);
        _visual.AddComponent<MeshRenderer>();
        return _object;
    }
}
