using Unity.Netcode;
using UnityEngine;
using UnityEngine.Pool;
using VContainer;
using VContainer.Unity;

// 네트워크로 생기는 프리팹을 컨테이너로 만들어 [Inject]가 들어가게 하고, 사라질 때는 풀에 돌려놓는다.
// NGO가 스폰·디스폰할 때 Instantiate/Destroy를 부른다. 호스트와 참가자 모두 같은 프리팹으로 등록해야 한다.
// 새로 만들 때는 처음부터 스폰 자리에 만들고, 풀에서 다시 꺼낼 때는 자리를 옮긴 다음에 켠다
// (켜진 뒤에 옮기면 OnEnable과 물리가 한 프레임 동안 옛 자리를 본다).
public sealed class InjectingPrefabHandler : INetworkPrefabInstanceHandler
{
    private readonly ObjectPool<NetworkObject> _pool;
    private Vector3 _pendingPosition;
    private Quaternion _pendingRotation;

    public InjectingPrefabHandler(IObjectResolver _resolver, NetworkObject _prefab)
    {
        _pool = new ObjectPool<NetworkObject>(
            createFunc: () => _resolver.Instantiate(_prefab, _pendingPosition, _pendingRotation),
            actionOnRelease: _object =>
            {
                // 씬이 닫히며 이미 파괴된 오브젝트가 올 수 있다.
                if (_object != null)
                {
                    _object.gameObject.SetActive(false);
                }
            },
            actionOnDestroy: _object =>
            {
                if (_object != null)
                {
                    Object.Destroy(_object.gameObject);
                }
            });
    }

    public NetworkObject Instantiate(ulong _ownerClientId, Vector3 _position, Quaternion _rotation)
    {
        _pendingPosition = _position;
        _pendingRotation = _rotation;
        NetworkObject _object = _pool.Get();

        // 풀에서 꺼낸 것은 꺼져 있다. 자리를 먼저 옮기고 이전 속도를 지운 뒤에 켠다.
        if (!_object.gameObject.activeSelf)
        {
            _object.transform.SetPositionAndRotation(_position, _rotation);
            if (_object.TryGetComponent(out Rigidbody _rb) && !_rb.isKinematic)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }

            _object.gameObject.SetActive(true);
        }

        return _object;
    }

    public void Destroy(NetworkObject _networkObject)
    {
        // 이미 파괴된 것은 풀에 넣지 않는다(다시 꺼내 쓰면 안 되므로).
        if (_networkObject == null)
        {
            return;
        }

        _pool.Release(_networkObject);
    }
}
