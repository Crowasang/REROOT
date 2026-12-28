using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 세계수 맞는 곳: 정면 한 곳이 아니라 몸통·뿌리 어디든 도끼가 닿으면 맞는다(모델 모양 그대로의 충돌체로 본다).
public class WorldTreeViewTests
{
    private const float TRUNK_RADIUS = 5f;
    private const float REACH = 0.75f;
    private const float EXTRA = 2.5f;
    private const float RADIUS = 0.8f;
    private static readonly Vector3 TREE = new(5000f, 0f, 5000f);

    private GameObject _root;
    private GameObject _other;
    private WorldTreeView _view;

    [SetUp]
    public void SetUp()
    {
        _root = new GameObject("WorldTree");
        Transform _model = new GameObject("Model").transform;
        _model.SetParent(_root.transform);
        GameObject _trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Mesh _mesh = _trunk.GetComponent<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(_trunk.GetComponent<Collider>());
        _trunk.AddComponent<MeshCollider>().sharedMesh = _mesh;
        _trunk.transform.SetParent(_model);
        _trunk.transform.localScale = new Vector3(TRUNK_RADIUS * 2f, 20f, TRUNK_RADIUS * 2f);
        _root.transform.position = TREE;

        _view = _root.AddComponent<WorldTreeView>();
        SerializedObject _serialized = new(_view);
        _serialized.FindProperty("_model").objectReferenceValue = _model;
        _serialized.ApplyModifiedPropertiesWithoutUndo();
        Physics.SyncTransforms();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_root);
        if (_other != null)
        {
            Object.DestroyImmediate(_other);
        }
    }

    [Test]
    public void IsHitBy_FacingTrunkFromAnySide_True()
    {
        for (int _degrees = 0; _degrees < 360; _degrees += 30)
        {
            Vector3 _outward = Quaternion.Euler(0f, _degrees, 0f) * Vector3.back;

            Assert.IsTrue(Swing(EyeAt(_outward, 1f), -_outward), $"{_degrees}도 쪽에서 쳐도 맞아야 한다");
        }
    }

    [Test]
    public void IsHitBy_LookingDownAtRoot_True()
    {
        Vector3 _down = (Vector3.forward + Vector3.down).normalized;

        Assert.IsTrue(Swing(EyeAt(Vector3.back, 0.6f), _down));
    }

    [Test]
    public void IsHitBy_FacingAway_False()
    {
        Assert.IsFalse(Swing(EyeAt(Vector3.back, 0.6f), Vector3.back));
    }

    [Test]
    public void IsHitBy_TooFar_False()
    {
        Assert.IsFalse(Swing(EyeAt(Vector3.back, 5f), Vector3.forward));
    }

    [Test]
    public void IsHitBy_OtherObjectInFront_False()
    {
        _other = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Vector3 _eye = EyeAt(Vector3.back, 20f);
        _other.transform.position = _eye + Vector3.forward;
        Physics.SyncTransforms();

        Assert.IsFalse(Swing(_eye, Vector3.forward));
    }

    [Test]
    public void IsHitBy_ModelGone_False()
    {
        _view.SetModelVisible(false);
        Physics.SyncTransforms();

        Assert.IsFalse(Swing(EyeAt(Vector3.back, 1f), Vector3.forward));
    }

    // 몸통 겉에서 _distance만큼 떨어진 눈높이 자리
    private static Vector3 EyeAt(Vector3 _outward, float _distance)
    {
        return TREE + _outward * (TRUNK_RADIUS + _distance) + Vector3.up * 1.6f;
    }

    private bool Swing(Vector3 _eye, Vector3 _direction)
    {
        return _view.IsHitBy(_eye + _direction * REACH, _eye + _direction * (REACH + EXTRA), RADIUS);
    }
}
