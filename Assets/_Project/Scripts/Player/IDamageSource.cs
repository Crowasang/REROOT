using R3;

// 대상을 때려서 대미지를 내는 플레이어 컴포넌트(기본 공격, 패시브 스킬).
// PlayerController가 플레이어에 붙은 것을 모두 합쳐서 IPlayerControl.OnDamageDealt로 내보낸다.
public interface IDamageSource
{
    Observable<DamageHit> OnDamageDealt { get; }
}
