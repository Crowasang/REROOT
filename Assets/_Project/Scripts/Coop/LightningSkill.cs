using System.Collections.Generic;
using UnityEngine;

// 번개(Lightning). 휘두르기 판정 뒤 확률로, 방금 휘두른 범위 바로 바깥 나무들에 번개가 떨어진다(서버).
// 안쪽은 이미 벴으므로 바깥을 노리고, 줄기마다 둘레(공격 범위 × LightningBlastShare)까지 쳐서 범위 강화와 같이 커진다.
// 피해 = 기본 피해 × 배율. LightningChains ≥ 1이면 떨어진 자리마다 아직 서 있는 옆 나무 한 그루로 튀어 같은 피해를 준다.
public sealed class LightningSkill : ISwingSkill
{
    private readonly IStatService _stats;
    private readonly PlayerStatsData _data;
    private readonly ServerHitDealer _dealer;
    private readonly SkillEffects _effects;
    private readonly IForest _forest;
    private readonly List<int> _found = new();
    private readonly List<Vector3> _positions = new();
    private readonly List<int> _picked = new();
    private readonly List<int> _blastTrees = new();
    // 튀기기 후보: 앞쪽은 번개가 떨어진 자리, 뒤쪽은 그 뒤에도 서 있는 나무
    private readonly List<int> _chainTrees = new();
    private readonly List<Vector3> _chainPositions = new();
    private readonly List<int> _struck = new();
    private readonly List<int> _chainHits = new();
    private readonly List<int> _chainFromIndex = new();
    private readonly List<Vector3> _chainFrom = new();
    private readonly List<Vector3> _chainTo = new();

    public LightningSkill(IStatService _stats, PlayerStatsData _data, ServerHitDealer _dealer, SkillEffects _effects, IForest _forest)
    {
        this._stats = _stats;
        this._data = _data;
        this._dealer = _dealer;
        this._effects = _effects;
        this._forest = _forest;
    }

    public void ServerOnSwing(in SwingContext _context)
    {
        if (!ChanceRoll.Hit(_stats.Evaluate(StatType.LightningChance, 0f), Random.value))
        {
            return;
        }

        int _chains = Mathf.Max(0, Mathf.FloorToInt(_stats.Evaluate(StatType.LightningChains, 0f)));

        float _attackRadius = _stats.Evaluate(StatType.AttackRadius, _data.AttackRadius);
        float _blastRadius = _attackRadius * _data.LightningBlastShare;
        // 둘레 피해가 이미 벤 자리에 너무 겹치지 않게 반지름의 절반만큼 더 밖에서 고른다.
        float _innerRadius = _attackRadius + _blastRadius * 0.5f;
        float _outerRadius = _attackRadius + _blastRadius + _data.LightningRadius;
        float _chainRadius = _blastRadius + _data.LightningChainRadius;

        Vector3 _origin = _context.AttackPoint;
        _forest.QueryStanding(_origin, _outerRadius + (_chains > 0 ? _chainRadius : 0f), _found);
        _positions.Clear();
        foreach (int _index in _found)
        {
            _positions.Add(_forest.PlacementOf(_index).Position);
        }

        int _maxTargets = Mathf.Max(1, Mathf.FloorToInt(_stats.Evaluate(StatType.LightningTargets, _data.LightningMaxTargets)));
        LightningTargets.PickOutside(_positions, _origin, _context.Forward, _innerRadius, _outerRadius, _blastRadius * 1.5f, _maxTargets, _picked);
        if (_picked.Count == 0)
        {
            return;
        }

        int _damage = Mathf.Max(1, Mathf.RoundToInt(_context.Damage * _data.LightningDamageMultiplier));
        Vector3[] _strikes = new Vector3[_picked.Count];
        for (int i = 0; i < _picked.Count; i++)
        {
            _strikes[i] = _positions[_picked[i]];
            _forest.QueryHittable(_strikes[i], _blastRadius, _blastTrees);
            foreach (int _tree in _blastTrees)
            {
                Strike(_tree, _damage, _context);
            }
        }

        Chain(_chains, _chainRadius, _damage, _context);
        _effects.PlayLightning(_strikes, _chainFrom.ToArray(), _chainTo.ToArray());
    }

    // 튀기기: 한 번 튈 때마다 지금까지 맞은 자리가 각자 아직 서 있는 가장 가까운 옆 나무로 번개를 옮긴다.
    private void Chain(int _chains, float _radius, int _damage, in SwingContext _context)
    {
        _chainFrom.Clear();
        _chainTo.Clear();
        if (_chains <= 0)
        {
            return;
        }

        _struck.Clear();
        _chainTrees.Clear();
        _chainPositions.Clear();
        foreach (int _index in _picked)
        {
            _struck.Add(_chainTrees.Count);
            AddChainTree(_index);
        }

        for (int i = 0; i < _found.Count; i++)
        {
            if (_forest.IsStanding(_found[i]) && !_picked.Contains(i))
            {
                AddChainTree(i);
            }
        }

        for (int _wave = 0; _wave < _chains; _wave++)
        {
            LightningTargets.PickChain(_chainPositions, _struck, _radius, _chainHits, _chainFromIndex);
            if (_chainHits.Count == 0)
            {
                return;
            }

            for (int i = 0; i < _chainHits.Count; i++)
            {
                Strike(_chainTrees[_chainHits[i]], _damage, _context);
                _chainFrom.Add(_chainPositions[_chainFromIndex[i]]);
                _chainTo.Add(_chainPositions[_chainHits[i]]);
            }

            _struck.AddRange(_chainHits);
        }
    }

    private void AddChainTree(int _index)
    {
        _chainTrees.Add(_found[_index]);
        _chainPositions.Add(_positions[_index]);
    }

    private void Strike(int _tree, int _damage, in SwingContext _context)
    {
        if (_forest.IsStanding(_tree))
        {
            _dealer.DealTree(_context.OwnerClientId, _tree, _damage, _context.CritChance, _context.CritMultiplier);
        }
    }
}
