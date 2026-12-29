using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 타격 판정: 이번 타격이 쓰러뜨렸는지
public class HitEffectsTests
{
    private sealed class FakeTarget : IDamageable
    {
        public int Hp;
        public bool CanTakeDamage => Hp > 0;
        public void TakeDamage(int _damage) => Hp -= _damage;
    }

    [Test]
    public void Deal_ReportsFelled_OnlyWhenThisHitFells()
    {
        var _target = new FakeTarget { Hp = 10 };

        DamageHit _first = PlayerHit.Deal(_target, 4, 0f, 2f, Vector3.zero);
        DamageHit _second = PlayerHit.Deal(_target, 6, 0f, 2f, Vector3.zero);

        Assert.IsFalse(_first.IsFelled);
        Assert.IsTrue(_second.IsFelled);
    }
}
