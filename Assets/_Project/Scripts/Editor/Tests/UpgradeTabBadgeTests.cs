using System.Collections.Generic;
using NUnit.Framework;

// 강화창 탭 배지: 그 탭에서 지금 살 수 있는 카드 수만 센다.
public class UpgradeTabBadgeTests
{
    [Test]
    public void Count_OnlyAffordableInCategory()
    {
        UpgradeData _axeA = UpgradeTestUtil.CreateUpgrade("axe_a");
        UpgradeData _axeB = UpgradeTestUtil.CreateUpgrade("axe_b");
        UpgradeData _axeExpensive = UpgradeTestUtil.CreateUpgrade("axe_c");
        UpgradeData _skill = UpgradeTestUtil.CreateUpgrade("skill");
        UpgradeTestUtil.SetCategory(_skill, UpgradeCategory.Skill);
        Dictionary<UpgradeData, UpgradeNodeState> _states = new()
        {
            [_axeA] = UpgradeNodeState.Affordable,
            [_axeB] = UpgradeNodeState.Affordable,
            [_axeExpensive] = UpgradeNodeState.TooExpensive,
            [_skill] = UpgradeNodeState.Affordable,
        };

        Assert.AreEqual(2, UpgradeTabBadge.Count(_states, UpgradeCategory.Axe));
        Assert.AreEqual(1, UpgradeTabBadge.Count(_states, UpgradeCategory.Skill));
        Assert.AreEqual(0, UpgradeTabBadge.Count(_states, UpgradeCategory.Carry));
    }
}
