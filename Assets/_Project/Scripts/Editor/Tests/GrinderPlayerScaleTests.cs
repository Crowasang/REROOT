using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

// 분쇄기는 처음부터 한 사람이 벤 목재를 바로 갈 수 있어야 하고(시작하자마자 쌓이면 골드가 안 들어와 답답하다),
// 씨앗 분쇄 강화는 골드 강화를 많이 산 뒤에도 효과가 그대로여야 한다.
public class GrinderPlayerScaleTests
{
    private const string SETTINGS_PATH = "Assets/_Project/Data/Coop/CoopSettings_01_Default.asset";
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private const float MIN_BASE_SPEED = 5f;

    [Test]
    public void BaseGrindSpeed_KeepsUpWithFirstChops()
    {
        Assert.GreaterOrEqual(LoadSettings().GrindWoodPerSecond, MIN_BASE_SPEED);
    }

    [Test]
    public void GrindSpeed_RisesWithEveryPlayer()
    {
        IReadOnlyList<float> _scales = LoadSettings().GrindSpeedByPlayers;
        Assert.AreEqual(1f, _scales[0]);
        for (int i = 1; i < _scales.Count; i++) Assert.Greater(_scales[i], _scales[i - 1]);
    }

    [Test]
    public void SeedGrinderUpgrades_MultiplyGoldUpgrades()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        UpgradeEffect[] _effects = _catalog.Upgrades.Where(_upgrade => _upgrade.Id.StartsWith("seed_roaring_grinder_"))
            .Select(_upgrade => _upgrade.Effects.Single()).ToArray();
        Assert.AreEqual(2, _effects.Length);
        // 기본값에 더하면(Flat) 골드 강화의 %가 그 위에 곱해진다
        foreach (UpgradeEffect _effect in _effects) Assert.AreEqual(StatModifierType.Flat, _effect.ModifierType);
        // 설명이 "50% 빠르게"이므로 기본 속도의 절반이어야 한다
        foreach (UpgradeEffect _effect in _effects) Assert.AreEqual(LoadSettings().GrindWoodPerSecond * 0.5f, _effect.ValuePerLevel, 0.001f);
    }

    private static CoopSettings LoadSettings() => AssetDatabase.LoadAssetAtPath<CoopSettings>(SETTINGS_PATH);
}
