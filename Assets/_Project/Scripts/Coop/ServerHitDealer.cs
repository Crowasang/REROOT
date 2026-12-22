using UnityEngine;

// 서버 전용 타격 처리. 기본 휘두르기와 스킬(파편·번개·길을 여는 도끼·정화의 물결)이 같은 길로 때리도록 한곳에 모았다.
// 숲의 나무는 번호로 친다(DealTree): 친 사람을 TreeFellerLedger에 적고(쓰러지면 그 사람 가방에 목재, WoodChunkSpawner),
// 숲에 피해를 준 뒤 NetworkForest로 모든 화면에 알린다. 나무가 아닌 대상(IDamageable)은 Deal로 친다.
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

    /// <summary>번호의 나무를 친다. 치명타는 나무마다 따로 굴린다. 이미 쓰러졌거나 없는 나무면 피해 0을 돌려준다. _isWave = 정화의 물결 타격(목재가 분쇄기로 바로 간다).</summary>
    public DamageHit DealTree(ulong _attackerClientId, int _index, int _damage, float _critChance, float _critMultiplier, bool _isWave = false)
    {
        if (!_forest.IsStanding(_index))
        {
            return new DamageHit(Vector3.zero, 0, false);
        }

        int _amount = PlayerHit.RollDamage(_damage, _critChance, _critMultiplier, out bool _isCritical);
        _fellers.Record(_index, _attackerClientId, _isWave);
        ForestHit _hit = _forest.Hit(_index, _amount, _isCritical);
        _networkForest.BroadcastHit(_index, _amount, _isCritical);
        return new DamageHit(_hit.Position, _amount, _isCritical, _hit.IsFelled);
    }

    /// <summary>나무가 아닌 대상. 치명타는 대상마다 따로 굴린다.</summary>
    public DamageHit Deal(IDamageable _target, int _damage, float _critChance, float _critMultiplier, Vector3 _fallback)
    {
        return PlayerHit.Deal(_target, _damage, _critChance, _critMultiplier, _fallback);
    }
}
