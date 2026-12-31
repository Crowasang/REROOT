using System.Collections.Generic;
using UnityEngine;

// 파편(Splinter). 휘두르기로 나무를 쓰러뜨리면 그 자리 둘레 나무도 확률(SplinterDamage)로 같은 피해를 받는다(치명타 없음, 안 걸린 나무는 건드리지 않는다).
// 연쇄(SplinterChain 스탯)가 있으면 파편으로 쓰러진 나무 자리에서 다시 터진다(파도 수만큼, 한 번에 SplinterMaxHits 스탯 그루까지).
// 계산은 SplinterChain(순수)에 있다.
public sealed class SplinterSkill : ISwingSkill
{
    private readonly IStatService _stats;
    private readonly PlayerStatsData _data;
    private readonly ServerHitDealer _dealer;
    private readonly IForest _forest;

    public SplinterSkill(IStatService _stats, PlayerStatsData _data, ServerHitDealer _dealer, IForest _forest)
    {
        this._stats = _stats;
        this._data = _data;
        this._dealer = _dealer;
        this._forest = _forest;
    }

    public void ServerOnSwing(in SwingContext _context)
    {
        if (_context.FelledPositions.Count == 0)
        {
            return;
        }

        int _swingDamage = _context.Damage;
        float _ratio = _stats.Evaluate(StatType.SplinterDamage, 0f);
        if (_ratio <= 0f)
        {
            return;
        }

        float _radius = _stats.Evaluate(StatType.SplinterRadius, _data.SplinterRadius);
        int _waves = Mathf.Max(0, Mathf.FloorToInt(_stats.Evaluate(StatType.SplinterChain, 0f)));
        ulong _owner = _context.OwnerClientId;
        int _maxHits = SplinterLimit.MaxHits(_stats.Evaluate(StatType.SplinterMaxHits, _data.SplinterMaxHits));
        SplinterChain.Run(_context.FelledPositions, _waves, _maxHits,
            (_center, _results) => _forest.QueryHittable(_center, _radius, _results),
            _index =>
            {
                int _damage = Splinter.Damage(_swingDamage, _ratio, UnityEngine.Random.value);
                if (_damage <= 0)
                {
                    return new SplinterHit(false, Vector3.zero);
                }

                DamageHit _hit = _dealer.DealTree(_owner, _index, _damage, 0f, 1f);
                return new SplinterHit(_hit.IsFelled, _hit.Position);
            });
    }
}
