using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;

// 씬 관리를 끈 상태에서 참가자가 씬에 놓인 네트워크 오브젝트를 지우지 않고 그대로 다시 쓰는지.
public class ScenePlacedObjectHandlerTests
{
    private GameObject _sceneObject;
    private NetworkObject _networkObject;
    private ScenePlacedObjectHandler _handler;

    [SetUp]
    public void SetUp()
    {
        _sceneObject = new GameObject("ScenePlacedTestObject");
        _networkObject = _sceneObject.AddComponent<NetworkObject>();
        _handler = new ScenePlacedObjectHandler(_networkObject);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_sceneObject);
    }

    [Test]
    public void Instantiate_ReturnsTheSceneInstance()
    {
        NetworkObject _result = _handler.Instantiate(0, new Vector3(5, 0, 5), Quaternion.identity);
        Assert.AreSame(_networkObject, _result);
    }

    [Test]
    public void Destroy_KeepsTheSceneInstanceAliveAndActive()
    {
        _handler.Destroy(_networkObject);
        Assert.IsTrue(_sceneObject != null);
        Assert.IsTrue(_sceneObject.activeSelf);
    }

    [Test]
    public void Instantiate_AfterDestroy_ReturnsTheSameInstanceActive()
    {
        _handler.Destroy(_networkObject);
        NetworkObject _result = _handler.Instantiate(0, Vector3.zero, Quaternion.identity);
        Assert.AreSame(_networkObject, _result);
        Assert.IsTrue(_result.gameObject.activeSelf);
    }

    [Test]
    public void Instantiate_InactiveSceneInstance_TurnsItOn()
    {
        _sceneObject.SetActive(false);
        NetworkObject _result = _handler.Instantiate(0, Vector3.zero, Quaternion.identity);
        Assert.IsTrue(_result.gameObject.activeSelf);
    }
}
