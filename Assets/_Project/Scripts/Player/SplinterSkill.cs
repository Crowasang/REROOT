using System.Collections.Generic;
using R3;
using UnityEngine;
using VContainer;

// 일반 강화 "Splinter". 휘두르기로 나무를 쓰러뜨리면, 그 피해의 일부(SplinterDamage)를 쓰러진 나무 둘레의 나무에도 준다.
// 휘두르기(PlayerAttack)로 쓰러뜨렸을 때만 터진다. Splinter 피해로 쓰러진 나무는 다시 터지지 않는다(연쇄 폭발 방지).
[RequireComponent(typeof(PlayerAttack))]
public class SplinterSkill : MonoBehaviour, IDamageSource
{
    private readonly Subject<DamageHit> _onDamageDealt = new();
    private readonly DamageableQuery _query = new();
    private readonly List<IDamageable> _found = new();
    private PlayerStats _stats;

    public Observable<DamageHit> OnDamageDealt => _onDamageDealt;

    [Inject]
    public void Construct(PlayerStats _stats)
    {
        this._stats = _stats;
    }

    private void Start()
    {
        GetComponent<PlayerAttack>().OnDamageDealt.Where(_hit => _hit.IsFelled).Subscribe(OnFelled).AddTo(this);
    }

    private void OnDestroy()
    {
        _onDamageDealt.Dispose();
    }

    private void OnFelled(DamageHit _hit)
    {
        if (_stats == null)
        {
            return;
        }

        int _damage = Splinter.Damage(_hit.Amount, _stats.SplinterDamage.CurrentValue);
        if (_damage <= 0)
        {
            return;
        }

        // 쓰러진 나무는 이미 맞을 수 없으므로 목록에 들어오지 않는다.
        _query.Collect(_hit.Position, _stats.Data.SplinterRadius, _found);
        foreach (IDamageable _target in _found)
        {
            _onDamageDealt.OnNext(PlayerHit.Deal(_target, _damage, 0f, 1f, _hit.Position));
        }

        _found.Clear();
    }
}
