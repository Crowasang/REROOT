using DG.Tweening;
using Unity.Netcode;
using UnityEngine;
using VContainer;

// 세계수 베기(씬 NetworkObject, CoopScene의 WorldTree). 숲을 다 벤 뒤(Cleared) 세계수 구역 안에서 휘두른 도끼가 몸통에 닿으면
// 서버가 세고((접속 인원 × 사람당 횟수)번이면 쓰러짐 → 엔딩), 맞을 때마다 모든 화면에서 세계수가 흔들리고 소리가 난다.
public class WorldTreeSync : NetworkBehaviour
{
    private readonly WorldTreeHitLedger _ledger = new();
    private CoopRunSync _run;
    private WorldTreeSettings _settings;
    private WorldTreeView _view;
    private IAudioService _audio;

    [Inject]
    public void Construct(CoopRunSync _run, WorldTreeSettings _settings, WorldTreeView _view, IAudioService _audio)
    {
        this._run = _run;
        this._settings = _settings;
        this._view = _view;
        this._audio = _audio;
    }

    /// <summary>서버 전용. 세계수 구역 안의 도끼질: 타격점이 몸통(반지름 + 타격 범위)에 닿으면 한 번 센다.</summary>
    public void ServerHit(ulong _attacker, Vector3 _attackPoint, float _attackRadius)
    {
        if (!IsServer || _run == null || _run.State.CurrentValue != CoopRunState.Cleared)
        {
            return;
        }

        Vector3 _tree = _view.Position;
        if (!WorldTreeZone.IsInside(_attackPoint, _tree, _settings.TrunkRadius + _attackRadius))
        {
            return;
        }

        bool _isFelled = _ledger.Hit(_attacker, NetworkManager.ConnectedClientsIds.Count, _settings.HitsPerPlayer);
        HitRpc(SurfacePoint(_attackPoint, _tree), _isFelled);
        if (_isFelled)
        {
            _run.ServerEnd();
        }
    }

    // 몸통 표면에서 친 쪽(소리 위치)
    private Vector3 SurfacePoint(Vector3 _attackPoint, Vector3 _tree)
    {
        Vector3 _flat = new(_attackPoint.x - _tree.x, 0f, _attackPoint.z - _tree.z);
        Vector3 _direction = _flat.sqrMagnitude > 1e-4f ? _flat.normalized : Vector3.back;
        return new Vector3(_tree.x, _attackPoint.y, _tree.z) + _direction * _settings.TrunkRadius;
    }

    [Rpc(SendTo.Everyone)]
    private void HitRpc(Vector3 _point, bool _isFelled)
    {
        if (_view == null)
        {
            return;
        }

        Transform _model = _view.ModelRoot;
        _model.DOComplete();
        _model.DOShakeRotation(_settings.ShakeSeconds, new Vector3(_settings.ShakeDegrees, 0f, _settings.ShakeDegrees), 12, 90f, true);
        _audio?.PlaySfxAt(SoundId.Chop, _point);
        if (_isFelled)
        {
            _audio?.PlaySfxAt(SoundId.TreeFall, _point);
        }
    }

    public override void OnDestroy()
    {
        if (_view != null)
        {
            _view.ModelRoot.DOKill();
        }

        base.OnDestroy();
    }
}
