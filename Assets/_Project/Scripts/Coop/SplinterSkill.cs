using System.Collections.Generic;
using UnityEngine;

// 파편(Splinter). 휘두르기로 나무를 쓰러뜨리면 그 자리 둘레 나무에 기본 피해의 일부를 준다(치명타 없음).
// 파편으로 쓰러진 나무는 다시 터지지 않는다(이 스킬 안에서만 돌고 쓰러진 자리 목록에 넣지 않는다).
public sealed class SplinterSkill : ISwingSkill
{
    private readonly IStatService _stats;
    private readonly PlayerStatsData _data;
    private readonly ServerHitDealer _dealer;
    private readonly DamageableQuery _query = new();
    private readonly List<IDamageable> _targets = new();

    public SplinterSkill(IStatService _stats, PlayerStatsData _data, ServerHitDealer _dealer)
    {
        this._stats = _stats;
        this._data = _data;
        this._dealer = _dealer;
    }

    public void ServerOnSwing(in SwingContext _context)
    {
        if (_context.FelledPositions.Count == 0)
        {
            return;
        }

        int _damage = Splinter.Damage(_context.Damage, _stats.Evaluate(StatType.SplinterDamage, 0f));
        if (_damage <= 0)
        {
            return;
        }

        for (int i = 0; i < _context.FelledPositions.Count; i++)
        {
            Vector3 _position = _context.FelledPositions[i];
            _query.Collect(_position, _data.SplinterRadius, _targets);
            foreach (IDamageable _target in _targets)
            {
                _dealer.Deal(_context.OwnerClientId, _target, _damage, 0f, 1f, _position);
            }
        }

        _targets.Clear();
    }
}
