using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

// 골드 강화 실제 값: 한 갈래가 정답이 되지 않게 같은 단계의 카드는 값이 비슷하고, 단계가 오를수록 차츰 비싸진다.
// 값이 갑자기 뛰지 않고, 다음 단계 첫 값이 앞 단계 끝 값 바로 위라 조금만 더 모으면 건너뛸 수도 있다.
// 값은 ArtSource/Scripts/balance/pacing/tier.py에서 1~4명을 흉내 내 정했다.
public class UpgradeTierPriceTests
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private const string ID_PREFIX = "coop_";
    private const string WAVE_ID = "coop_cleansing_wave";
    private const int MAX_TOTAL_LEVELS = 110;
    // 첫 강화를 사 보는 튜토리얼 값(강철 도끼날 첫 칸)
    private const long TUTORIAL_PRICE = 100;
    private const int MAX_CARD_LEVELS = 3;
    // 같은 단계 카드의 첫 값 차이. 한 칸짜리 큰 카드(도끼)가 조금 비싸다
    private const float SAME_TIER_SPREAD = 1.8f;
    // 값을 차례로 늘어놓았을 때 바로 다음 값까지의 배율
    private const float MAX_JUMP = 1.7f;
    // 다음 단계 첫 값 ÷ 앞 단계에서 가장 비싼 칸
    private const float MAX_TIER_GAP = 1.5f;

    private static readonly string[][] TIERS =
    {
        new[] { "honed_edge_1", "swift_swing_1", "roomy_pack_1", "trail_boots_1", "grinder_overdrive_1", "prime_timber_1", "bigger_logs" },
        new[] { "wide_swing_1", "axe_steel", "quick_feed_1", "roomy_pack_2", "wood_recall_1", "bountiful_harvest_1" },
        new[] { "splinter_1", "trail_boots_2", "roomy_pack_3", "grinder_overdrive_2", "lucky_harvest_1", "crew_hire_1", "crew_axe_1" },
        new[] { "swift_swing_2", "axe_double", "warp_charge_1", "wood_recall_2", "prime_timber_2", "crew_hire_2" },
        new[] { "wide_swing_2", "boomerang", "storm_caller", "wood_recall_3", "grinder_overdrive_3", "crew_hire_3" },
        new[] { "splinter_2", "axe_diamond", "trail_boots_3", "wood_recall_5", "bountiful_harvest_2", "lucky_harvest_2", "crew_hire_4" },
        new[] { "swift_swing_3", "splinter_reach", "pack_mule", "grinder_overdrive_4" },
        new[] { "wide_swing_3", "axe_fantasy", "wood_recall_6", "prime_timber_3", "crew_hire_5" },
    };

    private Dictionary<string, UpgradeData> _gold;

    [SetUp]
    public void SetUp()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        Assert.IsNotNull(_catalog, CATALOG_PATH);
        _gold = _catalog.Upgrades.Where(_upgrade => _upgrade.Currency == UpgradeCurrency.Wood).ToDictionary(_upgrade => _upgrade.Id);
    }

    [Test]
    public void Tiers_CoverEveryGoldUpgradeButTheWave()
    {
        IEnumerable<string> _expected = TIERS.SelectMany(_tier => _tier).Select(_id => ID_PREFIX + _id).Append(WAVE_ID);
        CollectionAssert.AreEquivalent(_expected, _gold.Keys);
    }

    [Test]
    public void Levels_StayModest()
    {
        Assert.LessOrEqual(_gold.Values.Sum(_upgrade => _upgrade.MaxLevel), MAX_TOTAL_LEVELS);
        foreach (UpgradeData _upgrade in _gold.Values)
        {
            Assert.LessOrEqual(_upgrade.MaxLevel, MAX_CARD_LEVELS, _upgrade.DisplayName);
        }
    }

    [Test]
    public void SameTier_StartsAtSimilarPrice()
    {
        foreach (string[] _tier in TIERS)
        {
            // 강철 도끼날의 첫 칸은 첫 강화 튜토리얼 값이라 단계 값(2칸째 ÷ 배율)과 다르다
            float[] _starts = Cards(_tier).Where(_upgrade => _upgrade.Id != "coop_honed_edge_1").Select(_upgrade => (float)_upgrade.GetCost(0)).ToArray();
            Assert.LessOrEqual(_starts.Max() / _starts.Min(), SAME_TIER_SPREAD, _tier[0]);
        }
    }

    [Test]
    public void NextTier_StartsJustAbovePreviousTier()
    {
        for (int i = 1; i < TIERS.Length; i++)
        {
            long _previousTop = Cards(TIERS[i - 1]).Max(LastCost);
            long _nextStart = Cards(TIERS[i]).Min(_upgrade => _upgrade.GetCost(0));
            long _previousStart = Cards(TIERS[i - 1]).Max(_upgrade => _upgrade.GetCost(0));
            Assert.Greater(_nextStart, _previousStart, TIERS[i][0]);
            Assert.LessOrEqual((float)_nextStart / _previousTop, MAX_TIER_GAP, TIERS[i][0]);
        }
    }

    [Test]
    public void Prices_NeverJumpSuddenly()
    {
        long[] _prices = _gold.Values.Where(_upgrade => _upgrade.Id != WAVE_ID)
            .SelectMany(_upgrade => Enumerable.Range(0, _upgrade.MaxLevel).Select(_level => _upgrade.GetCost(_level)))
            .Where(_price => _price > TUTORIAL_PRICE)
            .OrderBy(_price => _price).ToArray();
        for (int i = 1; i < _prices.Length; i++)
        {
            Assert.LessOrEqual((float)_prices[i] / _prices[i - 1], MAX_JUMP, $"{_prices[i - 1]} → {_prices[i]}");
        }
    }

    private IEnumerable<UpgradeData> Cards(string[] _tier) => _tier.Select(_id => _gold[ID_PREFIX + _id]);

    private static long LastCost(UpgradeData _upgrade) => _upgrade.GetCost(_upgrade.MaxLevel - 1);
}
