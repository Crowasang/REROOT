using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 공격력 강화(Steel Edge)를 다 사면 보통 숲 나무는 한 방에 쓰러진다.
public class SteelEdgeOneHitTests
{
    private const string UPGRADE_PATH = "Assets/_Project/Data/Upgrades/Coop/CoopUpgrade_01_HonedEdge1.asset";
    private const string PLAYER_PATH = "Assets/_Project/Data/Player/PlayerStats_01_Default.asset";
    private const string TREE_PATH = "Assets/_Project/Data/Trees/Tree_01_WeepingWillow.asset";

    [Test]
    public void MaxedSteelEdge_FellsForestTreeInOneHit()
    {
        UpgradeData _upgrade = AssetDatabase.LoadAssetAtPath<UpgradeData>(UPGRADE_PATH);
        PlayerStatsData _player = AssetDatabase.LoadAssetAtPath<PlayerStatsData>(PLAYER_PATH);
        TreeData _tree = AssetDatabase.LoadAssetAtPath<TreeData>(TREE_PATH);

        int _damage = Mathf.RoundToInt(_player.Damage + _upgrade.Effects[0].ValuePerLevel * _upgrade.MaxLevel);

        Assert.AreEqual(StatType.AttackDamage, _upgrade.Effects[0].Stat);
        Assert.GreaterOrEqual(_damage, _tree.MaxHp);
    }
}
