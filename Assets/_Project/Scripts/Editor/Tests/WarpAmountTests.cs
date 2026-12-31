using System.Linq;
using NUnit.Framework;
using UnityEditor;

// 목재 회수: 시간마다 가방 최대치의 일정 비율만큼이 저절로 분쇄기로 간다. 간격과 비율을 골드 강화로 올린다.
public class WarpAmountTests
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";

    // 든 양이 달라도 최대치의 비율만큼 보내고, 든 것보다 많이는 못 보낸다. 벤 목재는 최대치를 넘겨 들 수도 있다.
    [TestCase(1000, 1000, 0.3f, 300)]
    [TestCase(500, 1000, 0.3f, 300)]
    [TestCase(200, 1000, 0.3f, 200)]
    [TestCase(1500, 1000, 0.3f, 300)]
    [TestCase(1500, 1000, 1f, 1000)]
    [TestCase(0, 1000, 0.3f, 0)]
    [TestCase(1000, 1000, 0f, 0)]
    public void Of_IsTheShareOfTheCapacity(int _wood, int _capacity, float _share, int _expected)
    {
        Assert.AreEqual(_expected, WarpAmount.Of(_wood, _capacity, _share));
    }

    // 조금 남은 목재도 0으로 버려져 영영 안 나가는 일이 없다.
    [Test]
    public void Of_SendsAtLeastOne()
    {
        Assert.AreEqual(1, WarpAmount.Of(1, 1, 0.3f));
    }

    // 씨앗이 아니라 골드 강화라 처음부터 살 수 있고, 조금씩 올라 다 사도 한 번에 전부는 아니다.
    [Test]
    public void Cards_AreGoldUpgradesOpenFromTheStart()
    {
        UpgradeData[] _cards = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH).Upgrades.Where(_card => _card.Effects.Any(_effect => _effect.Stat == StatType.WarpShare)).ToArray();
        UpgradeData _first = _cards.Single(_card => _card.Id == "coop_wood_warp_1");
        float ShareOf(UpgradeData _card) => _card.Effects.Single(_effect => _effect.Stat == StatType.WarpShare).ValuePerLevel;

        Assert.IsTrue(_cards.All(_card => _card.Currency == UpgradeCurrency.Wood));
        Assert.IsEmpty(_first.Prerequisites);
        Assert.LessOrEqual(ShareOf(_first), 0.05f);
        Assert.Less(_cards.Sum(_card => ShareOf(_card) * _card.MaxLevel), 1f);
    }

    // 간격도 한 번에 반으로 줄지 않고 조금씩 줄어, 다 사면 절반보다 짧아진다.
    [Test]
    public void Interval_ShrinksLittleByLittle()
    {
        UpgradeData[] _cards = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH).Upgrades.Where(_card => _card.Effects.Any(_effect => _effect.Stat == StatType.WarpCooldown)).ToArray();
        float CutOf(UpgradeData _card) => -_card.Effects.Single(_effect => _effect.Stat == StatType.WarpCooldown).ValuePerLevel;

        Assert.LessOrEqual(CutOf(_cards.Single(_card => _card.Id == "coop_warp_charge_1")), 0.1f);
        Assert.That(_cards.Sum(_card => CutOf(_card) * _card.MaxLevel), Is.InRange(0.55f, 0.75f));
    }

    // 다른 강화처럼 "무엇 +몇 %" 한 줄로만 적는다.
    [TestCase("coop_wood_warp_1")]
    [TestCase("coop_wood_warp_2")]
    [TestCase("coop_wood_warp_3")]
    public void Card_IsDescribedLikeOtherUpgrades(string _id)
    {
        UpgradeData _card = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH).Upgrades.Single(_upgrade => _upgrade.Id == _id);

        Assert.AreEqual($"Auto delivery +{_card.Effects[0].ValuePerLevel * 100f:0}%", _card.Description);
    }
}
