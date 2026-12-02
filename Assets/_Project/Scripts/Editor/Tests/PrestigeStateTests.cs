using NUnit.Framework;
using R3;

// 환생 스킬창 단계: 씨앗으로 영구 강화를 사고, Continue로 일반 강화 화면에 돌아간다.
public class PrestigeStateTests
{
    private Wallet _wallet;
    private UpgradeData _axe;
    private UpgradeData _roots;
    private UpgradeService _upgrades;
    private PrestigeService _prestige;
    private FakePrestigeView _view;
    private FakeGameStateMachine _owner;
    private PrestigeState _state;

    [SetUp]
    public void SetUp()
    {
        _wallet = new Wallet();
        _axe = UpgradeTestUtil.CreateUpgrade("axe", 10, 10);
        _roots = UpgradeTestUtil.CreateUpgrade("roots", 1, 1);
        UpgradeTestUtil.SetCurrency(_roots, UpgradeCurrency.Seed);
        UpgradeCatalog _catalog = UpgradeTestUtil.CreateCatalog(null, _axe, _roots);
        _upgrades = new UpgradeService(_catalog, _wallet);
        _prestige = new PrestigeService(_wallet, _upgrades, PrestigeTestUtil.CreateSettings());
        _view = new FakePrestigeView();
        _owner = new FakeGameStateMachine();
        _state = new PrestigeState(_upgrades, _wallet, _catalog, _view, _prestige);
    }

    [TearDown]
    public void TearDown()
    {
        _state.Exit();
        _prestige.Dispose();
        _upgrades.Dispose();
        _wallet.Dispose();
    }

    [Test]
    public void Enter_ShowsSeedsAndOnlySeedUpgrades()
    {
        _wallet.AddSeeds(1);

        _state.Enter(_owner);

        Assert.IsTrue(_view.IsShown);
        Assert.AreEqual(1, _view.Seeds);
        Assert.IsTrue(_view.States.ContainsKey(_roots));
        Assert.IsFalse(_view.States.ContainsKey(_axe), "목재 강화는 환생 창에 그리지 않는다");
        Assert.AreEqual(UpgradeNodeState.Affordable, _view.States[_roots]);
    }

    [Test]
    public void ClickSeedUpgrade_BuysWithSeeds()
    {
        _wallet.AddSeeds(1);
        _state.Enter(_owner);

        _view.NodeClicks.OnNext(_roots);

        Assert.AreEqual(1, _upgrades.GetLevel(_roots));
        Assert.AreEqual(0, _view.Seeds);
        CollectionAssert.Contains(_view.Purchased, _roots);
        Assert.AreEqual(UpgradeNodeState.Maxed, _view.States[_roots]);
    }

    [Test]
    public void ClickWithoutSeeds_Rejects()
    {
        _state.Enter(_owner);

        _view.NodeClicks.OnNext(_roots);

        Assert.AreEqual(0, _upgrades.GetLevel(_roots));
        CollectionAssert.Contains(_view.Rejected, _roots);
    }

    [Test]
    public void Continue_GoesToUpgradeScreen()
    {
        _state.Enter(_owner);

        _view.ContinueClicks.OnNext(Unit.Default);

        CollectionAssert.AreEqual(new[] { typeof(UpgradeState) }, _owner.Requested);
    }

    [Test]
    public void Exit_HidesView()
    {
        _state.Enter(_owner);
        _state.Exit();

        Assert.IsFalse(_view.IsShown);
    }
}
