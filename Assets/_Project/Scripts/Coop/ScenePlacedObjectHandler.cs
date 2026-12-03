using Unity.Netcode;
using UnityEngine;

// 씬에 놓인 네트워크 오브젝트(숲, 팀 돈, 분쇄기)를 참가자 쪽에서도 그대로 쓰게 한다.
// 씬 관리를 끈 NGO는 접속할 때 참가자의 씬 오브젝트를 지우고 프리팹으로 다시 만든다.
// 그러면 프리팹이 아닌 것은 만들지 못하고, 다시 만든 것은 컨테이너의 [Inject]와 등록이 빠진다.
// 이 핸들러가 걸려 있으면 NGO는 지우는 대신 Destroy를, 만드는 대신 Instantiate를 부르므로 원래 것을 돌려준다.
public sealed class ScenePlacedObjectHandler : INetworkPrefabInstanceHandler
{
    private readonly NetworkObject _sceneObject;

    public ScenePlacedObjectHandler(NetworkObject _sceneObject)
    {
        this._sceneObject = _sceneObject;
    }

    public NetworkObject Instantiate(ulong _ownerClientId, Vector3 _position, Quaternion _rotation)
    {
        // 씬에 놓인 자리를 그대로 쓴다(서버도 같은 자리에 있다).
        if (!_sceneObject.gameObject.activeSelf)
        {
            _sceneObject.gameObject.SetActive(true);
        }

        return _sceneObject;
    }

    public void Destroy(NetworkObject _networkObject)
    {
        // 씬 오브젝트는 씬과 함께 사라진다. 접속을 끊거나 다시 접속해도 남겨 두고 다시 쓴다.
    }
}
