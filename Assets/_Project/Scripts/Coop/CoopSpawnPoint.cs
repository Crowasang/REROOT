using UnityEngine;
using VContainer;

// ICoopSpawnPoint 구현. 이 오브젝트 위치(TreeSpawner가 나무를 비워 두는 지점)에 _centerOffset을 더한 곳을 가운데로 쓴다.
public class CoopSpawnPoint : MonoBehaviour, ICoopSpawnPoint
{
    [Tooltip("이 오브젝트(나무를 비워 두는 지점, 분쇄기 자리)에서 플레이어 시작 가운데까지의 월드 거리. 분쇄기 몸 안에 서지 않게 앞쪽으로 둔다.")]
    [SerializeField] private Vector3 _centerOffset;

    private CoopSettings _settings;

    [Inject]
    public void Construct(CoopSettings _settings)
    {
        this._settings = _settings;
    }

    public Vector3 PositionFor(ulong _clientId)
    {
        return transform.position + _centerOffset + SpawnOffset.For(_clientId, _settings.SpawnSpacing);
    }
}
