using UnityEngine;

// 대상 하나를 때리는 공통 처리. 치명타를 굴리고, 맞기 전 위치를 잡아 두고, 피해를 준 뒤 그 결과를 돌려준다.
// 기본 공격과 패시브 스킬이 같은 규칙으로 때리도록 한곳에 모았다.
public static class PlayerHit
{
    /// <summary>치명타는 대상마다 따로 굴린다. 위치를 알 수 없는 대상이면 fallback 위치에 숫자를 띄운다.</summary>
    public static DamageHit Deal(IDamageable _target, int _baseDamage, float _critChance, float _critMultiplier, Vector3 _fallbackPosition)
    {
        float _roll = Random.value;
        bool _isCritical = CriticalHit.IsCritical(_critChance, _roll);
        int _damage = CriticalHit.Apply(_baseDamage, _critChance, _critMultiplier, _roll);

        // 쓰러지면 풀로 돌아가며 위치가 바뀔 수 있으므로 때리기 전에 위치를 잡아 둔다.
        Vector3 _position = _target is Component _component ? _component.transform.position : _fallbackPosition;
        bool _wasStanding = _target.CanTakeDamage;
        _target.TakeDamage(_damage);
        return new DamageHit(_position, _damage, _isCritical, _wasStanding && !_target.CanTakeDamage);
    }
}
