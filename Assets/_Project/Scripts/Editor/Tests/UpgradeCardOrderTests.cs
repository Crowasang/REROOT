using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

// 강화창 카드는 카탈로그 순서로 놓인다. 이름이 이어지는 카드(I, II, III…)는 탭 안에서 떨어지지 않고 차례로 붙어 있어야 한다.
public class UpgradeCardOrderTests
{
    private const string CATALOG_PATH = "Assets/_Project/Data/Upgrades/UpgradeCatalog_02_Coop.asset";
    private static readonly string[] NUMERALS = { "I", "II", "III", "IV", "V" };

    [Test]
    public void NumberedCards_FollowEachOther()
    {
        UpgradeCatalog _catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CATALOG_PATH);
        Assert.IsNotNull(_catalog, CATALOG_PATH);
        foreach (IGrouping<(UpgradeCurrency, UpgradeCategory), UpgradeData> _tab in _catalog.Upgrades.GroupBy(_upgrade => (_upgrade.Currency, _upgrade.Category)))
        {
            List<string> _names = _tab.Select(_upgrade => _upgrade.DisplayName).ToList();
            for (int i = 0; i < _names.Count; i++)
            {
                int _split = _names[i].LastIndexOf(' ');
                int _number = _split < 0 ? -1 : System.Array.IndexOf(NUMERALS, _names[i].Substring(_split + 1));
                if (_number <= 0)
                {
                    continue;
                }

                string _previous = $"{_names[i].Substring(0, _split)} {NUMERALS[_number - 1]}";
                Assert.AreEqual(_previous, i > 0 ? _names[i - 1] : null, $"{_names[i]} 바로 앞 카드");
            }
        }
    }
}
