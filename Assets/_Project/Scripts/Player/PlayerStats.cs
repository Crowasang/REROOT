using System;
using R3;
using UnityEngine;

// 실행 중 플레이어 능력치 = 기본값(PlayerStatsData) + 강화(IStatService).
// 강화를 사거나 세이브를 불러오면 IStatService가 알려 주고, 여기서 다시 계산한다.
// 이동·공격은 매번 여기서 현재 값을 읽으므로 강화가 바로 반영된다.
public sealed class PlayerStats : IDisposable
{
    private readonly PlayerStatsData _data;
    private readonly IStatService _stats;

    private readonly ReactiveProperty<float> _moveSpeed = new();
    private readonly ReactiveProperty<float> _turnSpeed = new();
    private readonly ReactiveProperty<int> _damage = new();
    private readonly ReactiveProperty<float> _attacksPerSecond = new();
    private readonly ReactiveProperty<float> _attackReach = new();
    private readonly ReactiveProperty<float> _attackRadius = new();
    private readonly ReactiveProperty<float> _attackHeight = new();
    private readonly ReactiveProperty<float> _critChance = new();
    private readonly ReactiveProperty<float> _axeThrowChance = new();
    private readonly ReactiveProperty<float> _lightningChance = new();
    private readonly ReactiveProperty<int> _lightningChains = new();
    private readonly IDisposable _subscription;

    public PlayerStats(PlayerStatsData _data, IStatService _stats)
    {
        this._data = _data;
        this._stats = _stats;

        Recalculate();
        _subscription = this._stats.OnChanged.Subscribe(_ => Recalculate());
    }

    public ReadOnlyReactiveProperty<float> MoveSpeed => _moveSpeed;
    public ReadOnlyReactiveProperty<float> TurnSpeed => _turnSpeed;
    public ReadOnlyReactiveProperty<int> Damage => _damage;
    public ReadOnlyReactiveProperty<float> AttacksPerSecond => _attacksPerSecond;
    public ReadOnlyReactiveProperty<float> AttackReach => _attackReach;
    public ReadOnlyReactiveProperty<float> AttackRadius => _attackRadius;
    public ReadOnlyReactiveProperty<float> AttackHeight => _attackHeight;
    public ReadOnlyReactiveProperty<float> CritChance => _critChance;

    // 치명타 배율은 강화 대상이 아니라 기본값 그대로 쓴다.
    public float CritMultiplier => _data.CritMultiplier;

    // 환생 영구 강화로 생기는 확률. 나머지 스킬 수치(거리, 반경, 배율)는 강화 대상이 아니라 Data에서 바로 읽는다.
    public ReadOnlyReactiveProperty<float> AxeThrowChance => _axeThrowChance;
    public ReadOnlyReactiveProperty<float> LightningChance => _lightningChance;

    // 번개를 맞은 나무가 옆 나무로 튀는 횟수(Lightning 2단계부터 1).
    public ReadOnlyReactiveProperty<int> LightningChains => _lightningChains;
    public PlayerStatsData Data => _data;

    public void Dispose()
    {
        _subscription.Dispose();
        _moveSpeed.Dispose();
        _turnSpeed.Dispose();
        _damage.Dispose();
        _attacksPerSecond.Dispose();
        _attackReach.Dispose();
        _attackRadius.Dispose();
        _attackHeight.Dispose();
        _critChance.Dispose();
        _axeThrowChance.Dispose();
        _lightningChance.Dispose();
        _lightningChains.Dispose();
    }

    private void Recalculate()
    {
        _moveSpeed.Value = _stats.Evaluate(StatType.MoveSpeed, _data.MoveSpeed);
        _damage.Value = Mathf.Max(1, Mathf.RoundToInt(_stats.Evaluate(StatType.AttackDamage, _data.Damage)));
        _attacksPerSecond.Value = Mathf.Max(0.1f, _stats.Evaluate(StatType.AttacksPerSecond, _data.AttacksPerSecond));
        _attackReach.Value = _stats.Evaluate(StatType.AttackReach, _data.AttackReach);
        _attackRadius.Value = _stats.Evaluate(StatType.AttackRadius, _data.AttackRadius);
        _critChance.Value = Mathf.Clamp01(_stats.Evaluate(StatType.CritChance, _data.CritChance));
        _axeThrowChance.Value = Mathf.Clamp01(_stats.Evaluate(StatType.AxeThrowChance, _data.AxeThrowChance));
        _lightningChance.Value = Mathf.Clamp01(_stats.Evaluate(StatType.LightningChance, _data.LightningChance));
        _lightningChains.Value = Mathf.Max(0, Mathf.FloorToInt(_stats.Evaluate(StatType.LightningChains, 0f)));

        // 회전 속도와 타격 높이는 강화 대상이 아니라 기본값 그대로 쓴다.
        _turnSpeed.Value = _data.TurnSpeed;
        _attackHeight.Value = _data.AttackHeight;
    }
}
