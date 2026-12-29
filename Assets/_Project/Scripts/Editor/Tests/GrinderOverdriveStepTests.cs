using System.Linq;
using NUnit.Framework;
using UnityEditor;

// 분쇄 강화(Grinder Overdrive) 실제 값: 한 칸에 속도가 확 뛰면 그 전에는 목재가 쌓이고 그 뒤에는 남아돈다.
// 어느 칸을 사도 조금씩 오르고, 다음 카드의 첫 값은 앞 카드의 끝 값보다 싸지 않아야 한다.
public class GrinderOverdriveStepTests
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private const string ID_PREFIX = "coop_grinder_overdrive_";
    private const int CARD_COUNT = 6;
    private const float MAX_STEP = 1.65f;

    [Test]
    public void EveryLevel_RaisesSpeedLittleByLittle()
    {
        float _speed = 1f;
        foreach (UpgradeData _card in LoadCards())
        {
            float _perLevel = _card.Effects.Single(_effect => _effect.Stat == StatType.GrindSpeed).ValuePerLevel;
            for (int i = 0; i < _card.MaxLevel; i++)
            {
                float _next = _speed + _perLevel;
                Assert.LessOrEqual(_next / _speed, MAX_STEP, $"{_card.DisplayName} {i + 1}칸");
                _speed = _next;
            }
        }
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

    private static UpgradeData[] LoadCards()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        Assert.IsNotNull(_catalog, CATALOG_PATH);
        UpgradeData[] _cards = _catalog.Upgrades.Where(_upgrade => _upgrade.Id.StartsWith(ID_PREFIX)).OrderBy(_upgrade => _upgrade.Id).ToArray();
        Assert.AreEqual(CARD_COUNT, _cards.Length);
        return _cards;
    }
}
