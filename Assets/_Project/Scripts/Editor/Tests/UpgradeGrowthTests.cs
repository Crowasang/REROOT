using System.Linq;
using NUnit.Framework;
using UnityEditor;

// 골드 강화의 한 칸 효과는 처음엔 작고 뒤 카드로 갈수록 크다. 카드에 적히는 숫자도 같은 순서로 커진다.
// 공격력은 카드가 한 장뿐이라 뺀다.
public class UpgradeGrowthTests
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private const float MIN_GROWTH = 1.15f;

    [TestCase(StatType.AttacksPerSecond, "coop_swift_swing_1", "coop_swift_swing_2", "coop_swift_swing_3")]
    [TestCase(StatType.MoveSpeed, "coop_trail_boots_1", "coop_trail_boots_2", "coop_trail_boots_3")]
    [TestCase(StatType.AttackRadius, "coop_wide_swing_1", "coop_wide_swing_2", "coop_wide_swing_3")]
    [TestCase(StatType.AttackRadius, "coop_axe_steel", "coop_axe_double", "coop_axe_diamond", "coop_axe_fantasy")]
    [TestCase(StatType.BackpackCapacity, "coop_roomy_pack_1", "coop_roomy_pack_2", "coop_roomy_pack_3", "coop_pack_mule")]
    [TestCase(StatType.WarpShare, "coop_wood_warp_1", "coop_wood_warp_2", "coop_wood_warp_3")]
    [TestCase(StatType.WarpCooldown, "coop_warp_charge_1", "coop_warp_charge_2")]
    [TestCase(StatType.WoodGain, "coop_bigger_logs", "coop_bigger_logs_2", "coop_bigger_logs_3")]
    [TestCase(StatType.GrindSpeed, "coop_grinder_overdrive_1", "coop_grinder_overdrive_2", "coop_grinder_overdrive_3", "coop_grinder_overdrive_4")]
    [TestCase(StatType.MoneyPerWood, "coop_prime_timber_1", "coop_prime_timber_2", "coop_prime_timber_3")]
    [TestCase(StatType.BackpackCapacity, "seed_deep_pockets_1", "seed_deep_pockets_2")]
    public void LaterCard_GivesMorePerLevel(StatType _stat, params string[] _ids)
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        Assert.IsNotNull(_catalog, CATALOG_PATH);
        UpgradeEffect[] _effects = _ids
            .Select(_id => _catalog.Upgrades.Single(_upgrade => _upgrade.Id == _id).Effects.Single(_effect => _effect.Stat == _stat)).ToArray();
        for (int i = 1; i < _effects.Length; i++)
        {
            Assert.AreEqual(_effects[0].ModifierType, _effects[i].ModifierType, _ids[i]);
            Assert.GreaterOrEqual(_effects[i].ValuePerLevel / _effects[i - 1].ValuePerLevel, MIN_GROWTH, _ids[i]);
        }
    }
}
