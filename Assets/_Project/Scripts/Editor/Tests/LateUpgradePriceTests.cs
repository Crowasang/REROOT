using System.Linq;
using NUnit.Framework;
using UnityEditor;

// 후반 강화 실제 값: 베는 속도를 몇 배로 뛰게 하는 운반 강화가 다른 강화와 섞여 있으면 5분 안에 다 사져 숲이 순식간에 끝난다.
// 그래서 골드·분쇄·도끼를 먼저, 운반 강화를 그다음, 정화의 물결을 맨 끝에 사게 값을 둔다.
public class LateUpgradePriceTests
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private const string WAVE_ID = "coop_cleansing_wave";
    // 물결만 모아서 일찍 끝내는 지름길이 이득이 되지 않는 값(다음으로 비싼 칸의 배수)
    private const long WAVE_TIMES = 7;

    // 살 때마다 1.1~1.8배로 뛰는 운반 강화(가방, 회수, 순간 이동)와 그만큼 필요한 마지막 분쇄 강화
    private static readonly string[] BURST_IDS =
    {
        "coop_warp_charge_2", "coop_wood_recall_5", "coop_grinder_overdrive_6", "coop_wood_recall_6", "coop_pack_mule",
    };

    // 첫 칸이 싸서 일찍 사기 시작하지만 끝 칸은 운반 강화와 같은 때에 사는 카드
    private const string LONG_CARD_ID = "coop_roomy_pack_3";

    [Test]
    public void BurstUpgrades_CostMoreThanEveryOtherUpgrade()
    {
        UpgradeData[] _gold = LoadGoldUpgrades();
        long _others = _gold.Where(_upgrade => !BURST_IDS.Contains(_upgrade.Id) && _upgrade.Id != WAVE_ID && _upgrade.Id != LONG_CARD_ID)
            .Max(LastCost);
        foreach (string _id in BURST_IDS)
        {
            Assert.Greater(_gold.Single(_upgrade => _upgrade.Id == _id).GetCost(0), _others, _id);
        }
    }

    [Test]
    public void CleansingWave_CostsFarMoreThanAnyOtherLevel()
    {
        UpgradeData[] _gold = LoadGoldUpgrades();
        long _next = _gold.Where(_upgrade => _upgrade.Id != WAVE_ID).Max(LastCost);
        Assert.GreaterOrEqual(_gold.Single(_upgrade => _upgrade.Id == WAVE_ID).GetCost(0), _next * WAVE_TIMES);
    }

    private static long LastCost(UpgradeData _upgrade) => _upgrade.GetCost(_upgrade.MaxLevel - 1);

    private static UpgradeData[] LoadGoldUpgrades()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        Assert.IsNotNull(_catalog, CATALOG_PATH);
        return _catalog.Upgrades.Where(_upgrade => _upgrade.Currency == UpgradeCurrency.Wood).ToArray();
    }
}
