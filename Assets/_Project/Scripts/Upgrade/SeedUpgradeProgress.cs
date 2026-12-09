using System;
using System.Collections.Generic;

// 씨앗 강화(환생 스킬)를 모두 최대 단계로 샀는지 판정한다(순수). 다 샀으면 REROOT가 막히고 마지막 숲이 된다.
public static class SeedUpgradeProgress
{
    /// <summary>씨앗 강화가 하나 이상 있고 모두 최대 단계면 true. 돈 강화·빈 칸은 보지 않는다.</summary>
    public static bool AllOwned(IEnumerable<UpgradeData> _upgrades, Func<UpgradeData, int> _levelOf)
    {
        bool _hasSeed = false;
        foreach (UpgradeData _upgrade in _upgrades)
        {
            if (_upgrade == null || _upgrade.Currency != UpgradeCurrency.Seed)
            {
                continue;
            }

            _hasSeed = true;
            if (_levelOf(_upgrade) < _upgrade.MaxLevel)
            {
                return false;
            }
        }

        return _hasSeed;
    }
}
