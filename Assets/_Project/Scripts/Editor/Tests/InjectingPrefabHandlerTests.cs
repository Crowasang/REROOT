using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 풀에서 다시 꺼낸 오브젝트가 새 스폰 자리에서 켜지는지. 켜지는 순서(옮긴 뒤 켬)는 EditMode에서 OnEnable을 볼 수 없어 코드 검토로 확인한다.
public class InjectingPrefabHandlerTests
{
    private GameObject _prefabObject;
    private IObjectResolver _resolver;
    private InjectingPrefabHandler _handler;

    [SetUp]
    public void SetUp()
    {
        _prefabObject = new GameObject("HandlerTestPrefab");
        _prefabObject.AddComponent<NetworkObject>();
        _prefabObject.AddComponent<Rigidbody>();
        _resolver = new ContainerBuilder().Build();
        _handler = new InjectingPrefabHandler(_resolver, _prefabObject.GetComponent<NetworkObject>());
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_prefabObject);
    }

    [Test]
    public void FirstUse_SpawnsAtGivenPosition()
    {
        NetworkObject _object = _handler.Instantiate(0, new Vector3(1, 2, 3), Quaternion.identity);
        Assert.AreEqual(new Vector3(1, 2, 3), _object.transform.position);
        Object.DestroyImmediate(_object.gameObject);
    }

    [Test]
    public void Reuse_AtNewPositionAndActive()
    {
        NetworkObject _first = _handler.Instantiate(0, new Vector3(1, 2, 3), Quaternion.identity);
        _handler.Destroy(_first);
        Assert.IsFalse(_first.gameObject.activeSelf);

        NetworkObject _second = _handler.Instantiate(0, new Vector3(9, 8, 7), Quaternion.identity);
        Assert.AreSame(_first, _second);
        Assert.IsTrue(_second.gameObject.activeSelf);
        Assert.AreEqual(new Vector3(9, 8, 7), _second.transform.position);
        Object.DestroyImmediate(_second.gameObject);
    }

    [Test]
    public void Destroy_AlreadyDestroyedObject_DoesNotThrowAndIsNotReused()
    {
        NetworkObject _first = _handler.Instantiate(0, Vector3.zero, Quaternion.identity);
        Object.DestroyImmediate(_first.gameObject);

        Assert.DoesNotThrow(() => _handler.Destroy(_first));

        NetworkObject _second = _handler.Instantiate(0, Vector3.one, Quaternion.identity);
        Assert.IsTrue(_second != null);
        Assert.IsTrue(_second.gameObject.activeSelf);
        Object.DestroyImmediate(_second.gameObject);
    }
}
