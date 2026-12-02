using System;
using R3;

// 환생. 이번 회차에 번 목재를 세고(지갑의 OnWoodEarned), 조건을 채우면 목재와 일반 강화를 초기화하고 씨앗을 준다.
// 씨앗 영구 강화·환생 횟수·누적 기록은 남는다. 일반 강화에는 스테이지 해금도 들어 있어서 스테이지도 처음으로 돌아간다.
// Root 계층에 있어 씬이 바뀌어도 유지되고, ISaveable로 저장된다.
public sealed class PrestigeService : IPrestigeService, ISaveable, IDisposable
{
    private readonly IWallet _wallet;
    private readonly IUpgradeService _upgrades;
    private readonly PrestigeSettings _settings;
    private readonly ReactiveProperty<int> _count = new(0);
    private readonly ReactiveProperty<int> _runWood = new(0);
    private readonly IDisposable _subscription;

    public PrestigeService(IWallet _wallet, IUpgradeService _upgrades, PrestigeSettings _settings)
    {
        this._wallet = _wallet;
        this._upgrades = _upgrades;
        this._settings = _settings;
        _subscription = _wallet.OnWoodEarned.Subscribe(_amount => _runWood.Value += _amount);
    }

    public ReadOnlyReactiveProperty<int> PrestigeCount => _count;
    public ReadOnlyReactiveProperty<int> RunWoodEarned => _runWood;
    public int RequiredWood => PrestigeRule.RequiredWood(_settings.BaseRequiredWood, _settings.RequiredGrowth, _count.Value);
    public int MaxPrestiges => _settings.MaxPrestiges;
    public bool IsMaxed => _count.Value >= _settings.MaxPrestiges;
    public float DamageMultiplier => PrestigeRule.DamageMultiplier(_count.Value, _settings.DamageBonusPerPrestige);
    public bool IsStageReached => RequiredUnlock == null || _upgrades.GetLevel(RequiredUnlock) > 0;
    public string RequiredStageName => RequiredUnlock != null ? RequiredUnlock.DisplayName : null;

    private UpgradeData RequiredUnlock => _settings.GetRequiredUnlock(_count.Value);
    public bool CanPrestige => PrestigeRule.CanPrestige(IsStageReached, _runWood.Value, RequiredWood, _count.Value, _settings.MaxPrestiges);

    public bool TryPrestige()
    {
        if (!CanPrestige)
        {
            return false;
        }

        _wallet.ClearWood();
        _wallet.AddSeeds(PrestigeRule.SeedsForPrestige(_settings.SeedsPerPrestige, _settings.ExtraSeedsPerPrestige, _count.Value));
        _runWood.Value = 0;
        _count.Value += 1;

        // 강화 초기화는 마지막에: 레벨 변경 알림으로 자동 저장이 돌 때 위 값들이 모두 바뀌어 있어야 한다.
        _upgrades.ResetRunUpgrades();
        return true;
    }

    public void Load(SaveData _data)
    {
        _count.Value = Math.Max(0, _data.PrestigeCount);
        _runWood.Value = Math.Max(0, _data.RunWoodEarned);
    }

    public void Write(SaveData _data)
    {
        _data.PrestigeCount = _count.Value;
        _data.RunWoodEarned = _runWood.Value;
    }

    public void Dispose()
    {
        _subscription.Dispose();
        _count.Dispose();
        _runWood.Dispose();
    }
}
