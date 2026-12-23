using NUnit.Framework;
using UnityEngine;

// 숲 렌더러 풀: 켜고 끄면 GPU Resident Drawer가 숲 전체 목록을 다시 만들므로, 거둔 나무는 끄지 않고 땅속으로 옮긴다.
public class ForestRendererPoolTests
{
    private GameObject _root;
    private Mesh _mesh;
    private ForestModel _model;
    private ForestRendererPool _pool;

    [SetUp]
    public void SetUp()
    {
        _root = new GameObject("Root");
        _mesh = new Mesh();
        _model = new ForestModel(_mesh, null, Matrix4x4.identity);
        _pool = new ForestRendererPool(_root.transform, 0);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_root);
        Object.DestroyImmediate(_mesh);
    }

    [Test]
    public void Release_렌더러를_끄지_않고_땅속으로_옮긴다()
    {
        Transform _tree = _pool.Get(_model, Matrix4x4.Translate(Vector3.one), true, 1f);

        _pool.Release(_model, _tree);

        Assert.IsTrue(_tree.gameObject.activeSelf);
        Assert.IsTrue(_tree.GetComponent<MeshRenderer>().enabled);
        Assert.AreEqual(ForestRendererPool.PARKED, _tree.position);
    }

    [Test]
    public void Get_거둔_것을_새_자리에_다시_세운다()
    {
        Transform _tree = _pool.Get(_model, Matrix4x4.identity, true, 1f);
        _pool.Release(_model, _tree);

        Transform _again = _pool.Get(_model, Matrix4x4.TRS(new Vector3(3f, 0f, 4f), Quaternion.identity, Vector3.one * 2f), true, 1f);

        Assert.AreSame(_tree, _again);
        Assert.AreEqual(new Vector3(3f, 0f, 4f), _again.position);
        Assert.AreEqual(2f, _again.localScale.x, 1e-4f);
    }
}
