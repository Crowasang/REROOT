using System.Collections.Generic;

// 강화창 탭 배지: 그 탭에서 지금 살 수 있는 카드 수.
public static class UpgradeTabBadge
{
    public static int Count(IReadOnlyDictionary<UpgradeData, UpgradeNodeState> _states, UpgradeCategory _category)
    {
        int _count = 0;
        foreach (KeyValuePair<UpgradeData, UpgradeNodeState> _pair in _states)
        {
            if (_pair.Key != null && _pair.Key.Category == _category && _pair.Value == UpgradeNodeState.Affordable)
            {
                _count++;
            }
        }

        return _count;
    }
}
