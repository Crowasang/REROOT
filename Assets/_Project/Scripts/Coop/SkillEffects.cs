using Unity.Netcode;
using UnityEngine;
using VContainer;

// 스킬 연출을 모든 화면에 그리는 씬 NetworkObject. 서버의 스킬이 부르면 RPC로 모두에게 보내고, 각 화면은 뷰(번개, 날린 도끼, 정화의 물결 고리)로 그린다.
public class SkillEffects : NetworkBehaviour
{
    [SerializeField] private LightningBoltView _lightning;
    [SerializeField] private ThrownAxeView _thrownAxe;
    [SerializeField] private CleansingWaveRingView _cleansingWaveRing;
    [Tooltip("목재 순간이동 연출. 월드 공간 파티클이며 플레이어 자리와 분쇄기에서 한 번씩 터뜨린다.")]
    [SerializeField] private ParticleSystem _warpBurst;
    [Tooltip("한 자리에서 터뜨리는 파티클 수")]
    [SerializeField, Min(1)] private int _warpBurstCount = 24;

    private PlayerStatsData _data;

    [Inject]
    public void Construct(PlayerStatsData _data)
    {
        this._data = _data;
    }

    /// <summary>서버에서만 부른다. strikes는 맞은 나무 밑동, chainFrom/chainTo는 튄 번개(같은 길이).</summary>
    public void PlayLightning(Vector3[] _strikes, Vector3[] _chainFrom, Vector3[] _chainTo)
    {
        if (IsSpawned && IsServer)
        {
            PlayLightningRpc(_strikes, _chainFrom, _chainTo);
        }
    }

    /// <summary>서버에서만 부른다. 도끼는 owner 플레이어에게 돌아온다.</summary>
    public void PlayAxeThrow(ulong _ownerClientId, Vector3 _start, Vector3 _far, float _duration, float _scale)
    {
        if (IsSpawned && IsServer)
        {
            // 남의 플레이어 오브젝트는 서버만 찾을 수 있으므로(참가자가 찾으면 NGO 에러), 서버가 찾아 참조로 실어 보낸다.
            NetworkObject _owner = NetworkManager.SpawnManager.GetPlayerNetworkObject(_ownerClientId);
            PlayAxeThrowRpc(_owner != null ? new NetworkObjectReference(_owner) : default, _start, _far, _duration, _scale);
        }
    }

    /// <summary>서버에서만 부른다. 목재가 from(플레이어)에서 to(분쇄기)로 순간이동했다.</summary>
    public void PlayWarp(Vector3 _from, Vector3 _to)
    {
        if (IsSpawned && IsServer)
        {
            PlayWarpRpc(_from, _to);
        }
    }

    /// <summary>서버에서만 부른다. center에서 초록 고리가 퍼진다(반경·시간은 CleansingWaveSettings).</summary>
    public void PlayCleansingWave(Vector3 _center)
    {
        if (IsSpawned && IsServer)
        {
            PlayCleansingWaveRpc(_center);
        }
    }

    [Rpc(SendTo.Everyone)]
    private void PlayCleansingWaveRpc(Vector3 _center)
    {
        if (_cleansingWaveRing != null)
        {
            _cleansingWaveRing.Play(_center);
        }
    }

    [Rpc(SendTo.Everyone)]
    private void PlayWarpRpc(Vector3 _from, Vector3 _to)
    {
        if (_warpBurst == null)
        {
            return;
        }

        ParticleSystem.EmitParams _params = new() { applyShapeToPosition = true };
        _params.position = _from + Vector3.up;
        _warpBurst.Emit(_params, _warpBurstCount);
        _params.position = _to;
        _warpBurst.Emit(_params, _warpBurstCount);
    }

    [Rpc(SendTo.Everyone)]
    private void PlayLightningRpc(Vector3[] _strikes, Vector3[] _chainFrom, Vector3[] _chainTo)
    {
        if (_lightning != null)
        {
            _lightning.Play(_strikes, _chainFrom, _chainTo);
        }
    }

    [Rpc(SendTo.Everyone)]
    private void PlayAxeThrowRpc(NetworkObjectReference _ownerReference, Vector3 _start, Vector3 _far, float _duration, float _scale)
    {
        if (_thrownAxe == null)
        {
            return;
        }

        // 주인이 없거나 이미 나갔으면 null: 도끼는 출발점으로 돌아온다.
        NetworkObject _owner = _ownerReference.TryGet(out NetworkObject _found) ? _found : null;
        _thrownAxe.Play(_owner != null ? _owner.transform : null, _start, _far, _duration, _data != null ? _data.AxeThrowSpin : 0f, _scale);
    }
}
