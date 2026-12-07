using System.Collections.Generic;
using UnityEngine;

// 번개(Lightning). 휘두르기 판정 뒤 확률로 플레이어 둘레의 가까운 나무 여러 그루에 번개가 떨어진다(서버).
// 피해 = 기본 피해 × 배율(치명타는 대상마다 따로). LightningChains ≥ 1이면 맞은 나무마다 옆 나무로 튀어 같은 피해를 준다.
public sealed class LightningSkill : ISwingSkill
{
    // 눈 높이에서 바닥 나무까지 닿도록 찾는 구의 반지름에 더하는 여유(대상은 Pick이 바닥 거리로 다시 거른다).
    private const float VERTICAL_SLACK = 2f;

    private readonly IStatService _stats;
    private readonly PlayerStatsData _data;
    private readonly ServerHitDealer _dealer;
    private readonly SkillEffects _effects;
    private readonly DamageableQuery _query = new();
    private readonly List<IDamageable> _found = new();
    private readonly List<Vector3> _positions = new();
    private readonly List<int> _picked = new();
    private readonly List<int> _struck = new();
    private readonly List<int> _chainHits = new();
    private readonly List<int> _chainFromIndex = new();
    private readonly List<Vector3> _chainFrom = new();
    private readonly List<Vector3> _chainTo = new();

    public LightningSkill(IStatService _stats, PlayerStatsData _data, ServerHitDealer _dealer, SkillEffects _effects)
    {
        this._stats = _stats;
        this._data = _data;
        this._dealer = _dealer;
        this._effects = _effects;
    }

    public void ServerOnSwing(in SwingContext _context)
    {
        if (!ChanceRoll.Hit(_stats.Evaluate(StatType.LightningChance, 0f), Random.value))
        {
            return;
        }

        int _chains = Mathf.Max(0, Mathf.FloorToInt(_stats.Evaluate(StatType.LightningChains, 0f)));

        // 튀기기가 있으면 번개 반경 바깥의 옆 나무까지 후보로 모은다(떨어지는 대상은 Pick이 번개 반경 안으로 거른다).
        Vector3 _origin = _context.Eye;
        float _searchRadius = _data.LightningRadius + (_chains > 0 ? _data.LightningChainRadius : 0f) + VERTICAL_SLACK;
        _query.Collect(_origin, _searchRadius, _found);
        _positions.Clear();
        foreach (IDamageable _target in _found)
        {
            _positions.Add(_target is Component _component ? _component.transform.position : _origin);
        }

        LightningTargets.Pick(_positions, _origin, _data.LightningRadius, _data.LightningMaxTargets, _picked);
        if (_picked.Count == 0)
        {
            _found.Clear();
            return;
        }

        int _damage = Mathf.Max(1, Mathf.RoundToInt(_context.Damage * _data.LightningDamageMultiplier));
        Vector3[] _strikes = new Vector3[_picked.Count];
        for (int i = 0; i < _picked.Count; i++)
        {
            Strike(_picked[i], _damage, _context);
            _strikes[i] = _positions[_picked[i]];
        }

        Chain(_chains, _damage, _context);
        _effects.PlayLightning(_strikes, _chainFrom.ToArray(), _chainTo.ToArray());
        _found.Clear();
    }

    // 튀기기: 한 번 튈 때마다 지금까지 맞은 나무가 각자 안 맞은 가장 가까운 옆 나무로 번개를 옮긴다.
    private void Chain(int _chains, int _damage, in SwingContext _context)
    {
        _chainFrom.Clear();
        _chainTo.Clear();
        _struck.Clear();
        _struck.AddRange(_picked);
        for (int _wave = 0; _wave < _chains; _wave++)
        {
            LightningTargets.PickChain(_positions, _struck, _data.LightningChainRadius, _chainHits, _chainFromIndex);
            if (_chainHits.Count == 0)
            {
                return;
            }

            for (int i = 0; i < _chainHits.Count; i++)
            {
                Strike(_chainHits[i], _damage, _context);
                _chainFrom.Add(_positions[_chainFromIndex[i]]);
                _chainTo.Add(_positions[_chainHits[i]]);
            }

            _struck.AddRange(_chainHits);
        }
    }

    private void Strike(int _index, int _damage, in SwingContext _context)
    {
        IDamageable _target = _found[_index];
        if (_target.CanTakeDamage)
        {
            _dealer.Deal(_context.OwnerClientId, _target, _damage, _context.CritChance, _context.CritMultiplier, _positions[_index]);
        }
    }
}
