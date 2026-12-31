using System.Linq;
using NUnit.Framework;
using UnityEditor;

// 마지막 강화(정화의 물결)의 실제 값과 목재를 옮기는 강화. 나머지 값의 규칙은 UpgradeTierPriceTests가 지킨다.
public class LateUpgradePriceTests
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private const string WAVE_ID = "coop_cleansing_wave";
    // 마지막 강화라 가장 비싸지만, 앞 칸보다 갑자기 뛰지는 않는다(다음으로 비싼 칸의 배수)
    private const float MAX_WAVE_TIMES = 1.5f;

    [Test]
    public void CleansingWave_IsTheMostExpensive_WithoutASuddenJump()
    {
        UpgradeData[] _gold = LoadGoldUpgrades();
        long _next = _gold.Where(_upgrade => _upgrade.Id != WAVE_ID).Max(LastCost);
        long _wave = _gold.Single(_upgrade => _upgrade.Id == WAVE_ID).GetCost(0);
        Assert.GreaterOrEqual(_wave, _next);
        Assert.LessOrEqual((float)_wave / _next, MAX_WAVE_TIMES);
    }

    // 목재 회수와 하는 일이 겹쳐 뿌리 회수 카드는 뺐다. 목재 회수는 남는다.
    [Test]
    public void Catalog_CarriesWoodByWarpOnly()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        StatType[] _stats = _catalog.Upgrades.SelectMany(_upgrade => _upgrade.Effects).Select(_effect => _effect.Stat).ToArray();

        CollectionAssert.DoesNotContain(_stats, StatType.RecallRatio);
        CollectionAssert.DoesNotContain(_stats, StatType.RecallInterval);
        CollectionAssert.Contains(_stats, StatType.WarpShare);
    }

    private static long LastCost(UpgradeData _upgrade) => _upgrade.GetCost(_upgrade.MaxLevel - 1);

    private static UpgradeData[] LoadGoldUpgrades()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        Assert.IsNotNull(_catalog, CATALOG_PATH);
        return _catalog.Upgrades.Where(_upgrade => _upgrade.Currency == UpgradeCurrency.Wood).ToArray();
    }
}
