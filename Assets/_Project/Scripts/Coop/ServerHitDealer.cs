using UnityEngine;

// 서버 전용 타격 처리. 대상을 PlayerHit.Deal로 때리고, 나무면 NetworkForest로 모든 화면에 맞은 것을 알린다.
// 기본 휘두르기와 스킬(파편·번개·도끼 던지기)이 같은 길로 때리도록 한곳에 모았다.
// 나무를 칠 때마다 친 사람을 TreeFellerLedger에 적어, 쓰러지면 그 사람 가방에 목재가 들어가게 한다(WoodChunkSpawner).
public sealed class ServerHitDealer
{
    private readonly IForest _forest;
    private readonly NetworkForest _networkForest;
    private readonly TreeFellerLedger _fellers;

    public ServerHitDealer(IForest _forest, NetworkForest _networkForest, TreeFellerLedger _fellers)
    {
        this._forest = _forest;
        this._networkForest = _networkForest;
        this._fellers = _fellers;
    }

    /// <summary>치명타는 대상마다 따로 굴린다. 번호는 때리기 전에 잡는다(쓰러지면 풀로 돌아가 번호를 잃는다).</summary>
    public DamageHit Deal(ulong _attackerClientId, IDamageable _target, int _damage, float _critChance, float _critMultiplier, Vector3 _fallback)
    {
        int _index = _target is Trees _tree ? _forest.IndexOf(_tree) : -1;
        if (_index >= 0)
        {
            _fellers.Record(_index, _attackerClientId);
        }

        DamageHit _hit = PlayerHit.Deal(_target, _damage, _critChance, _critMultiplier, _fallback);
        if (_index >= 0)
        {
            _networkForest.BroadcastHit(_index, _hit.Amount, _hit.IsCritical);
        }

        return _hit;
    }
}
