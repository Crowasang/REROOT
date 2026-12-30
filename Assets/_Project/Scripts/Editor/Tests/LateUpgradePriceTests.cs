using System.Linq;
using NUnit.Framework;
using UnityEditor;

// 마지막 강화(정화의 물결)와 목재 회수의 실제 값. 나머지 값의 규칙은 UpgradeTierPriceTests가 지킨다.
public class LateUpgradePriceTests
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private const string WAVE_ID = "coop_cleansing_wave";
    // 물결만 모아서 일찍 끝내는 지름길이 이득이 되지 않는 값(다음으로 비싼 칸의 배수)
    private const long WAVE_TIMES = 2;
    // 회수가 이보다 잦으면 가방 크기가 뜻이 없어져 Giant Pack을 사도 빨라지지 않는다
    private const float MIN_RECALL_SECONDS = 5f;
    private const string SETTINGS_PATH = "Assets/_Project/Data/Coop/CoopSettings_01_Default.asset";

    [Test]
    public void CleansingWave_CostsFarMoreThanAnyOtherLevel()
    {
        UpgradeData[] _gold = LoadGoldUpgrades();
        long _next = _gold.Where(_upgrade => _upgrade.Id != WAVE_ID).Max(LastCost);
        Assert.GreaterOrEqual(_gold.Single(_upgrade => _upgrade.Id == WAVE_ID).GetCost(0), _next * WAVE_TIMES);
    }

    [Test]
    public void Recall_AllUpgrades_KeepsBackpackMeaningful()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        CoopSettings _settings = AssetDatabase.LoadAssetAtPath<CoopSettings>(SETTINGS_PATH);
        float _flat = 0f;
        float _percent = 0f;
        foreach (UpgradeData _upgrade in _catalog.Upgrades)
        {
            foreach (UpgradeEffect _effect in _upgrade.Effects.Where(_effect => _effect.Stat == StatType.RecallInterval))
            {
                if (_effect.ModifierType == StatModifierType.Flat) _flat += _effect.ValuePerLevel * _upgrade.MaxLevel;
                else _percent += _effect.ValuePerLevel * _upgrade.MaxLevel;
            }
        }
        Assert.GreaterOrEqual((_settings.RecallIntervalSeconds + _flat) * (1f + _percent), MIN_RECALL_SECONDS);
    }

    private static long LastCost(UpgradeData _upgrade) => _upgrade.GetCost(_upgrade.MaxLevel - 1);

    private static UpgradeData[] LoadGoldUpgrades()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        Assert.IsNotNull(_catalog, CATALOG_PATH);
        return _catalog.Upgrades.Where(_upgrade => _upgrade.Currency == UpgradeCurrency.Wood).ToArray();
    }
}
