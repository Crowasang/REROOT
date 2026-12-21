using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 강화 트리 검사기: 카탈로그와 화면 노드가 어긋나거나 선행 관계가 꼬인 경우를 잡는다.
public class UpgradeTreeValidatorTests
{
    [Test]
    public void ValidTree_NoWarnings()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeData _ending = UpgradeTestUtil.CreateUpgrade("ending", 1, 10, _root);
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(_ending, _root, _ending);

        IReadOnlyList<string> _warnings = UpgradeTreeValidator.Validate(_catalog, new[] { _root, _ending });

        CollectionAssert.IsEmpty(_warnings);
    }

    // 다 사야 열리는 마지막 강화(정화의 물결)가 같은 재화 강화 하나를 빠뜨리면, 그걸 안 사고도 엔딩으로 간다.
    [Test]
    public void MaxedPrerequisites_MissingSameCurrencyUpgrade_Warns()
    {
        UpgradeData _a = UpgradeTestUtil.CreateUpgrade("a");
        UpgradeData _forgotten = UpgradeTestUtil.CreateUpgrade("forgotten");
        UpgradeData _last = UpgradeTestUtil.CreateUpgrade("last", 1, 10, _a);
        UpgradeTestUtil.SetRequiresMaxedPrerequisites(_last, true);
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(null, _a, _forgotten, _last);

        AssertWarns(UpgradeTreeValidator.Validate(_catalog, new[] { _a, _forgotten, _last }), "forgotten", "선행에 없음");
    }

    [Test]
    public void MaxedPrerequisites_AllSameCurrencyListed_NoWarnings()
    {
        UpgradeData _a = UpgradeTestUtil.CreateUpgrade("a");
        UpgradeData _b = UpgradeTestUtil.CreateUpgrade("b");
        UpgradeData _last = UpgradeTestUtil.CreateUpgrade("last", 1, 10, _a, _b);
        UpgradeTestUtil.SetRequiresMaxedPrerequisites(_last, true);
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(null, _a, _b, _last);

        CollectionAssert.IsEmpty(UpgradeTreeValidator.Validate(_catalog, new[] { _a, _b, _last }));
    }

    [Test]
    public void MissingNode_Warns()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeData _lonely = UpgradeTestUtil.CreateUpgrade("lonely");
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(null, _root, _lonely);

        AssertWarns(UpgradeTreeValidator.Validate(_catalog, new[] { _root }), "lonely", "노드 없음");
    }

    [Test]
    public void NodeNotInCatalog_Warns()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeData _stray = UpgradeTestUtil.CreateUpgrade("stray");
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(null, _root);

        AssertWarns(UpgradeTreeValidator.Validate(_catalog, new[] { _root, _stray }), "stray", "카탈로그에 없음");
    }

    [Test]
    public void DuplicateNode_Warns()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(null, _root);

        AssertWarns(UpgradeTreeValidator.Validate(_catalog, new[] { _root, _root }), "root", "중복");
    }

    [Test]
    public void PrerequisiteCycle_Warns()
    {
        UpgradeData _a = UpgradeTestUtil.CreateUpgrade("a");
        UpgradeData _b = UpgradeTestUtil.CreateUpgrade("b", 10, 10, _a);
        UpgradeTestUtil.SetPrerequisites(_a, _b);
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(null, _a, _b);

        IReadOnlyList<string> _warnings = UpgradeTreeValidator.Validate(_catalog, new[] { _a, _b });

        Assert.IsTrue(_warnings.Any(_w => _w.Contains("순환")), string.Join("\n", _warnings));
    }

    [Test]
    public void EndingNotInList_Warns()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeData _ending = UpgradeTestUtil.CreateUpgrade("ending", 1);
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(_ending, _root);

        AssertWarns(UpgradeTreeValidator.Validate(_catalog, new[] { _root }), "ending", "엔딩이 목록에 없음");
    }

    [Test]
    public void EndingMaxLevelNotOne_Warns()
    {
        UpgradeData _ending = UpgradeTestUtil.CreateUpgrade("ending", 3);
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(_ending, _ending);

        AssertWarns(UpgradeTreeValidator.Validate(_catalog, new[] { _ending }), "ending", "최대 레벨");
    }

    [Test]
    public void WoodUpgradeWithoutCategory_Warns()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeTestUtil.SetCategory(_root, UpgradeCategory.None);
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(null, _root);

        AssertWarns(UpgradeTreeValidator.Validate(_catalog, new[] { _root }), "root", "분류 없음");
    }

    [Test]
    public void SeedUpgradeWithoutCategory_NoWarnings()
    {
        UpgradeData _seed = UpgradeTestUtil.CreateUpgrade("seed");
        UpgradeTestUtil.SetCurrency(_seed, UpgradeCurrency.Seed);
        UpgradeTestUtil.SetCategory(_seed, UpgradeCategory.None);
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(null, _seed);

        CollectionAssert.IsEmpty(UpgradeTreeValidator.Validate(_catalog, new[] { _seed }));
    }

    private static void AssertWarns(IReadOnlyList<string> _warnings, string _id, string _keyword)
    {
        Assert.IsTrue(
            _warnings.Any(_w => _w.Contains(_id) && _w.Contains(_keyword)),
            $"'{_id}' / '{_keyword}' 경고가 없음:\n{string.Join("\n", _warnings)}");
    }
}
