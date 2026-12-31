using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 스킬 연출을 모든 화면에 그리는 씬 NetworkObject. 서버의 스킬이 부르면 RPC로 모두에게 보내고, 각 화면은 뷰(번개, 길을 여는 도끼, 굴러가는 통나무, 정화의 물결 고리)로 그린다.
public class SkillEffects : NetworkBehaviour, IEffectWarmup, IGoldenLogs
{
    private const float WARM_LANE = 4f;

    [SerializeField] private LightningBoltView _lightning;
    [SerializeField] private GiantAxeView _giantAxe;
    [SerializeField] private CleansingWaveRingView _cleansingWaveRing;
    [SerializeField] private RollingLogView _rollingLog;
    [Tooltip("목재 순간이동 연출. 월드 공간 파티클이며 플레이어 자리와 분쇄기에서 한 번씩 터뜨린다.")]
    [SerializeField] private ParticleSystem _warpBurst;
    [Tooltip("한 자리에서 터뜨리는 파티클 수")]
    [SerializeField, Min(1)] private int _warpBurstCount = 24;
    [Tooltip("보는 카메라에서 이 거리(m)보다 가까운 자리에서는 터뜨리지 않는다(내 몸에서 터지면 눈앞에 네모로 보인다).")]
    [SerializeField, Min(0f)] private float _warpBurstMinDistance = 4f;

    private readonly Subject<GoldenLogHit> _onGoldenLog = new();
    private ILocalPlayer _localPlayer;

    public Observable<GoldenLogHit> OnGoldenLog => _onGoldenLog;

    [Inject]
    public void Construct(ILocalPlayer _localPlayer)
    {
        this._localPlayer = _localPlayer;
    }

    /// <summary>스킬 연출을 이 화면에만 한 번씩 그려 둔다(로딩 화면 뒤).</summary>
    public void Warm(Vector3 _point, Vector3 _forward)
    {
        if (_lightning != null)
        {
            _lightning.Play(new[] { _point }, new[] { _point }, new[] { _point + _forward });
        }

        if (_giantAxe != null && GiantAxeLane.TryCreate(_point, _forward, WARM_LANE, WARM_LANE, out GiantAxeLane _lane))
        {
            _giantAxe.Warm(_lane);
        }

        if (_rollingLog != null && GiantAxeLane.TryCreate(_point, _forward, WARM_LANE, WARM_LANE, out GiantAxeLane _rollLane))
        {
            _rollingLog.Warm(_rollLane);
        }

        if (_cleansingWaveRing != null)
        {
            _cleansingWaveRing.Warm(_point);
        }

        if (_warpBurst != null)
        {
            BurstWarp(_point);
        }
    }

    /// <summary>서버에서만 부른다. strikes는 맞은 나무 밑동, chainFrom/chainTo는 튄 번개(같은 길이).</summary>
    public void PlayLightning(Vector3[] _strikes, Vector3[] _chainFrom, Vector3[] _chainTo)
    {
        if (IsSpawned && IsServer)
        {
            PlayLightningRpc(_strikes, _chainFrom, _chainTo);
        }
    }

    /// <summary>서버에서만 부른다. 거대한 도끼가 길을 내리찍는다(시간표는 GiantAxeSettings).</summary>
    public void PlayGiantAxe(GiantAxeLane _lane)
    {
        if (IsSpawned && IsServer)
        {
            PlayGiantAxeRpc(_lane.Origin, _lane.Forward, _lane.Length, _lane.Width);
        }
    }

    /// <summary>서버에서만 부른다. 큰 통나무가 길을 따라 굴러간다(속도는 RollingLogSettings).</summary>
    public void PlayRollingLog(GiantAxeLane _lane)
    {
        if (IsSpawned && IsServer)
        {
            PlayRollingLogRpc(_lane.Origin, _lane.Forward, _lane.Length, _lane.Width);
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

    /// <summary>서버에서만 부른다. 황금 통나무를 얻은 사람 화면에만 알린다(다른 사람 화면에는 보내지 않는다).</summary>
    public void PlayGoldenLog(ulong _clientId, Vector3 _position, long _gold)
    {
        if (IsSpawned && IsServer)
        {
            PlayGoldenLogRpc(_position, _gold, RpcTarget.Single(_clientId, RpcTargetUse.Temp));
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

    public override void OnDestroy()
    {
        _onGoldenLog.Dispose();
        base.OnDestroy();
    }

    [Rpc(SendTo.SpecifiedInParams)]
    private void PlayGoldenLogRpc(Vector3 _position, long _gold, RpcParams _rpcParams)
    {
        _onGoldenLog.OnNext(new GoldenLogHit(_position, _gold));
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

        BurstWarp(_from + Vector3.up);
        BurstWarp(_to);
    }

    private void BurstWarp(Vector3 _position)
    {
        CoopPlayer _me = _localPlayer?.Player.CurrentValue;
        if (_me != null && _me.Camera != null && !WarpBurstRule.IsVisible(_position, _me.Camera.transform.position, _warpBurstMinDistance))
        {
            return;
        }

        _warpBurst.Emit(new ParticleSystem.EmitParams { position = _position, applyShapeToPosition = true }, _warpBurstCount);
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
    private void PlayGiantAxeRpc(Vector3 _origin, Vector3 _forward, float _length, float _width)
    {
        if (_giantAxe != null && GiantAxeLane.TryCreate(_origin, _forward, _length, _width, out GiantAxeLane _lane))
        {
            _giantAxe.Play(_lane);
        }
    }

    [Rpc(SendTo.Everyone)]
    private void PlayRollingLogRpc(Vector3 _origin, Vector3 _forward, float _length, float _width)
    {
        if (_rollingLog != null && GiantAxeLane.TryCreate(_origin, _forward, _length, _width, out GiantAxeLane _lane))
        {
            _rollingLog.Play(_lane);
        }
    }
}
