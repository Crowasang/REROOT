using System.Linq;
using NUnit.Framework;
using UnityEditor;

// 분쇄 강화(Grinder Overdrive) 실제 값: 칸이 너무 많으면 분쇄기만 계속 사게 되고, 한 칸에 너무 뛰면 그 뒤로 남아돈다.
// 칸은 적게 두되 한 칸에 2.6배까지만 오르고, 다음 카드의 첫 값은 앞 카드의 끝 값보다 싸지 않아야 한다.
public class GrinderOverdriveStepTests
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private const string ID_PREFIX = "coop_grinder_overdrive_";
    private const int CARD_COUNT = 4;
    private const int MAX_LEVELS = 12;
    private const float MAX_STEP = 2.6f;
    private const float MIN_STEP = 1.3f;
    // 한 카드를 다 사고 다음 카드의 첫 칸(III·IV)이 두 배 가까이 뛰면 분쇄가 남아돌아 나머지 칸이 쓸모없어 보인다(2026-12-31 1인 플레이)
    private const int LATE_CARD = 2;
    private const float MAX_LATE_STEP = 2f;
    private const float MAX_FIRST_LATE_STEP = 1.8f;

    [Test]
    public void TotalLevels_StayFew()
    {
        Assert.LessOrEqual(LoadCards().Sum(_card => _card.MaxLevel), MAX_LEVELS);
    }

    [Test]
    public void EveryLevel_IsFeltButNeverTooBig()
    {
        float _speed = 1f;
        foreach (UpgradeData _card in LoadCards())
        {
            float _perLevel = _card.Effects.Single(_effect => _effect.Stat == StatType.GrindSpeed).ValuePerLevel;
            for (int i = 0; i < _card.MaxLevel; i++)
            {
                float _next = _speed + _perLevel;
                Assert.LessOrEqual(_next / _speed, MAX_STEP, $"{_card.DisplayName} {i + 1}칸");
                Assert.GreaterOrEqual(_next / _speed, MIN_STEP, $"{_card.DisplayName} {i + 1}칸");
                _speed = _next;
            }
        }
    }

    [Test]
    public void LateCards_DoNotLeaveGrinderIdle()
    {
        UpgradeData[] _cards = LoadCards();
        float _speed = 1f + _cards.Take(LATE_CARD).Sum(Total);
        Assert.LessOrEqual((_speed + PerLevel(_cards[LATE_CARD])) / _speed, MAX_FIRST_LATE_STEP);
        _speed += Total(_cards[LATE_CARD]);
        Assert.LessOrEqual((_speed + PerLevel(_cards[LATE_CARD + 1])) / _speed, MAX_LATE_STEP);
    }

    [Test]
    public void NextCard_IsNotCheaperThanLastLevelOfPreviousCard()
    {
        UpgradeData[] _cards = LoadCards();
        for (int i = 1; i < _cards.Length; i++)
        {
            UpgradeData _previous = _cards[i - 1];
            Assert.GreaterOrEqual(_cards[i].GetCost(0), _previous.GetCost(_previous.MaxLevel - 1), _cards[i].DisplayName);
        }
    }

    private static float PerLevel(UpgradeData _card) => _card.Effects.Single(_effect => _effect.Stat == StatType.GrindSpeed).ValuePerLevel;

    private static float Total(UpgradeData _card) => PerLevel(_card) * _card.MaxLevel;

    private static UpgradeData[] LoadCards()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        Assert.IsNotNull(_catalog, CATALOG_PATH);
        UpgradeData[] _cards = _catalog.Upgrades.Where(_upgrade => _upgrade.Id.StartsWith(ID_PREFIX)).OrderBy(_upgrade => _upgrade.Id).ToArray();
        Assert.AreEqual(CARD_COUNT, _cards.Length);
        return _cards;
    }
}
