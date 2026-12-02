using R3;
using UnityEngine;

// 플레이어 가짜. 휘두름과 타격을 바깥에서 흉내 낸다.
internal sealed class FakePlayerControl : IPlayerControl
{
    public readonly Subject<Unit> Swings = new();
    public readonly Subject<DamageHit> Hits = new();
    public bool IsControlEnabled;

    public Transform Transform => null;
    public Observable<Unit> OnSwing => Swings;
    public Observable<DamageHit> OnDamageDealt => Hits;

    public void SetControlEnabled(bool _isEnabled) => IsControlEnabled = _isEnabled;
}
