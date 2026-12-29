using Unity.Netcode;
using UnityEngine;
using VContainer;

// 바닥에 떨어진 작은 통나무 하나. 움직임은 서버가 물리로 계산하고(NetworkRigidbody가 참가자 쪽은 키네마틱으로 둔다)
// NetworkTransform이 위치를 보낸다. 줍기 판정은 서버만 한다.
// 몸통(캡슐)은 Ignore Raycast 레이어이고, 플레이어 Rigidbody가 이 레이어를 빼 두어(excludeLayers) 발에 차이지 않는다.
// 줍기 트리거는 Default 레이어 자식(PickupTrigger)에 있어 플레이어와 닿는다(트리거 알림은 이 Rigidbody로 온다).
[RequireComponent(typeof(Rigidbody))]
public class WoodChunk : NetworkBehaviour
{
    [Tooltip("줍기 트리거(반지름은 CoopSettings.PickupRadius로 맞춘다)")]
    [SerializeField] private SphereCollider _pickupTrigger;

    private readonly NetworkVariable<int> _amount = new();

    private IWoodChunkSpawner _spawner;
    private CoopSettings _settings;
    private Rigidbody _rb;

    /// <summary>이 조각에 남은 목재 양(서버만 쓴다)</summary>
    public NetworkVariable<int> Amount => _amount;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }

    [Inject]
    public void Construct(IWoodChunkSpawner _spawner, CoopSettings _settings)
    {
        this._spawner = _spawner;
        this._settings = _settings;
    }

    public override void OnNetworkSpawn()
    {
        _pickupTrigger.radius = _settings.PickupRadius;
        // 스폰 메시지에 올바른 양이 실리도록 스폰 중에 정한다(서버만, 스포너가 스폰 직전에 맡겨 둔 값).
        if (IsServer)
        {
            _amount.Value = _spawner.ServerTakePendingAmount();
        }
    }

    /// <summary>서버 전용. 양을 정하고 튀어나가는 속도를 준다(풀에서 다시 꺼낸 조각은 이전 속도를 지우고 시작한다).</summary>
    public void ServerLaunch(int _wood, Vector3 _velocity)
    {
        _amount.Value = _wood;
        if (_rb.isKinematic)
        {
            return;
        }

        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        _rb.AddForce(_velocity, ForceMode.VelocityChange);
        _rb.AddTorque(Random.insideUnitSphere * _velocity.magnitude, ForceMode.VelocityChange);
    }

    /// <summary>서버 전용. 가방에 담긴 만큼 덜어 낸다. 다 비면 풀로 돌려보낸다.</summary>
    public void ServerConsume(int _taken)
    {
        if (!IsServer || !IsSpawned)
        {
            return;
        }

        _amount.Value = Mathf.Max(0, _amount.Value - _taken);
        if (_amount.Value == 0)
        {
            _spawner.ServerRelease(this);
        }
    }

    // 줍기 트리거에 플레이어가 들어오면 서버가 그 사람 가방에 담아 준다.
    private void OnTriggerEnter(Collider _other)
    {
        if (!IsServer || !IsSpawned)
        {
            return;
        }

        Rigidbody _body = _other.attachedRigidbody;
        if (_body != null && _body.TryGetComponent(out PlayerBackpack _backpack))
        {
            _backpack.ServerTryPickUp(this);
        }
    }
}
