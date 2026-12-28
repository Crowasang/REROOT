using System;
using DG.Tweening;
using R3;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 세계수 베기(씬 NetworkObject, CoopScene의 WorldTree). 숲을 다 벤 뒤(Cleared) 세계수 구역 안에서 휘두른 도끼가 몸통이나 뿌리 어디든 닿으면
// 서버가 세고((접속 인원 × 사람당 횟수)번이면 쓰러짐 → 씨앗 심기 연출 → 엔딩), 맞을 때마다 모든 화면에서 세계수가 흔들리고 소리가 난다.
// 맞은 비율은 NetworkVariable로 나눠, 늦게 들어온 사람도 금이 뻗은 만큼 본다(금·잎은 WorldTreeDamagePresenter).
public class WorldTreeSync : NetworkBehaviour, IWorldTreeHits
{
    private readonly WorldTreeHitLedger _ledger = new();
    private readonly NetworkVariable<float> _ratio = new();
    private readonly ReactiveProperty<float> _ratioView = new(0f);
    private readonly Subject<WorldTreeHit> _onHit = new();
    private IDisposable _stateSubscription;
    private CoopRunSync _run;
    private WorldTreeSettings _settings;
    private WorldTreeView _view;
    private IAudioService _audio;

    public ReadOnlyReactiveProperty<float> Ratio => _ratioView;
    public Observable<WorldTreeHit> OnHit => _onHit;

    [Inject]
    public void Construct(CoopRunSync _run, WorldTreeSettings _settings, WorldTreeView _view, IAudioService _audio)
    {
        this._run = _run;
        this._settings = _settings;
        this._view = _view;
        this._audio = _audio;
    }

    public override void OnNetworkSpawn()
    {
        _ratio.OnValueChanged += HandleRatioChanged;
        _ratioView.Value = _ratio.Value;
        if (IsServer && _run != null)
        {
            // 쓰러졌는데 다시 "다 벴음"이나 "베는 중"이면(개발 메뉴로 되돌림) 금을 지우고 처음부터 센다.
            _stateSubscription?.Dispose();
            _stateSubscription = _run.State
                .Where(_state => _ledger.IsFelled && _state is CoopRunState.Playing or CoopRunState.Cleared)
                .Subscribe(_ => ResetHits());
        }
    }

    public override void OnNetworkDespawn()
    {
        _ratio.OnValueChanged -= HandleRatioChanged;
        _stateSubscription?.Dispose();
        _stateSubscription = null;
        _ledger.Reset();
        _ratioView.Value = 0f;
    }

    private void HandleRatioChanged(float _before, float _now)
    {
        _ratioView.Value = _now;
    }

    private void ResetHits()
    {
        _ledger.Reset();
        _ratio.Value = 0f;
    }

    /// <summary>서버 전용. 세계수 구역 안의 도끼질: 타격점에서 바라보는 쪽(_direction, 길이 1)으로 HitReach까지 몸통·뿌리에 닿으면 한 번 센다.</summary>
    public void ServerHit(ulong _attacker, Vector3 _attackPoint, Vector3 _direction, float _attackRadius)
    {
        if (!IsServer || _run == null || _run.State.CurrentValue != CoopRunState.Cleared)
        {
            return;
        }

        if (!_view.IsHitBy(_attackPoint, _attackPoint + _direction * _settings.HitReach, _attackRadius))
        {
            return;
        }

        int _players = NetworkManager.ConnectedClientsIds.Count;
        bool _isFelled = _ledger.Hit(_attacker, _players, _settings.HitsPerPlayer);
        _ratio.Value = _ledger.Ratio(_players, _settings.HitsPerPlayer);
        HitRpc(_attackPoint, _ratio.Value, _isFelled);
        if (_isFelled)
        {
            _run.ServerPlant(_ledger.LastHitter);
        }
    }

    [Rpc(SendTo.Everyone)]
    private void HitRpc(Vector3 _point, float _hitRatio, bool _isFelled)
    {
        if (_view == null)
        {
            return;
        }

        Transform _model = _view.ModelRoot;
        _model.DOComplete();
        _audio?.PlaySfxAt(SoundId.Chop, _point);
        _onHit.OnNext(new WorldTreeHit(_point, _hitRatio, _isFelled));
        if (_isFelled)
        {
            // 마지막 한 방은 흔들리지 않고 조용해진 뒤 넘어간다(WorldTreeFallScene).
            return;
        }

        _model.DOShakeRotation(_settings.ShakeSeconds, new Vector3(_settings.ShakeDegrees, 0f, _settings.ShakeDegrees), 12, 90f, true);
    }

#if UNITY_EDITOR
    // 개발용(에디터 전용): 플레이 중 호스트에서 이 컴포넌트를 오른쪽 클릭해 모두를 세계수 정면 앞으로 옮긴다.
    // Dev/Clear Forest만으로는 숲 나무가 그대로 서 있어 걸어갈 수 없다.
    private const float DEV_FRONT_DISTANCE = 66f;

    [ContextMenu("Dev/Warp Everyone To World Tree")]
    private void DevWarpToWorldTree()
    {
        if (!IsServer)
        {
            Debug.LogWarning("[WorldTreeSync] 플레이 중 호스트에서만 쓸 수 있다.");
            return;
        }

        Vector3 _front = new Vector3(_view.Position.x, 1f, _view.Position.z - DEV_FRONT_DISTANCE);
        int _order = 0;
        foreach (NetworkClient _client in NetworkManager.ConnectedClientsList)
        {
            if (_client.PlayerObject != null && _client.PlayerObject.TryGetComponent(out CoopPlayer _player))
            {
                _player.TeleportRpc(_front + Vector3.right * (_order * 2f));
                _order++;
            }
        }
    }
#endif

    public override void OnDestroy()
    {
        if (_view != null)
        {
            _view.ModelRoot.DOKill();
        }

        _stateSubscription?.Dispose();
        _ratioView.Dispose();
        _onHit.Dispose();
        base.OnDestroy();
    }
}
