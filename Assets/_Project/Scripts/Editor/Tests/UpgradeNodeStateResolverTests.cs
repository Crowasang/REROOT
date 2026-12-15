using NUnit.Framework;

// 강화 화면에서 노드를 어떤 모습으로 보여줄지 정하는 규칙
public class UpgradeNodeStateResolverTests
{
    private Wallet _wallet;

    [SetUp]
    public void SetUp()
    {
        _wallet = new Wallet();
        _wallet.AddWood(1000);
    }

    [TearDown]
    public void TearDown()
    {
        _wallet.Dispose();
    }

    [Test]
    public void Resolve_Maxed()
    {
        UpgradeData _upgrade = UpgradeTestUtil.CreateUpgrade("one", 1, 10);
        UpgradeService _service = CreateService(_upgrade);
        Assert.IsTrue(_service.TryPurchase(_upgrade));

        Assert.AreEqual(UpgradeNodeState.Maxed, UpgradeNodeStateResolver.Resolve(_service, _upgrade, 0, 0));
    }

    [Test]
    public void Resolve_OwnedEvenIfLocked()
    {
        // 선행 조건이 생기기 전에 산 강화가 세이브에 남아 있는 경우
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeData _child = UpgradeTestUtil.CreateUpgrade("child", 10, 10, _root);
        UpgradeService _service = CreateService(_root, _child);
        UpgradeTestUtil.SetLevel(_service, _child, 2);

        Assert.AreEqual(UpgradeNodeState.Owned, UpgradeNodeStateResolver.Resolve(_service, _child, 0, 0));
    }

    [Test]
    public void Resolve_LockedHidden()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeData _child = UpgradeTestUtil.CreateUpgrade("child", 10, 10, _root);
        UpgradeService _service = CreateService(_root, _child);

        Assert.AreEqual(UpgradeNodeState.Hidden, UpgradeNodeStateResolver.Resolve(_service, _child, 1000, 0));
    }

    [Test]
    public void Resolve_Affordable()
    {
        UpgradeData _upgrade = UpgradeTestUtil.CreateUpgrade("root", 10, 10);
        UpgradeService _service = CreateService(_upgrade);

        Assert.AreEqual(UpgradeNodeState.Affordable, UpgradeNodeStateResolver.Resolve(_service, _upgrade, 10, 0));
    }

    [Test]
    public void Resolve_TooExpensive()
    {
        UpgradeData _upgrade = UpgradeTestUtil.CreateUpgrade("root", 10, 10);
        UpgradeService _service = CreateService(_upgrade);

        Assert.AreEqual(UpgradeNodeState.TooExpensive, UpgradeNodeStateResolver.Resolve(_service, _upgrade, 9, 0));
    }

    [Test]
    public void Resolve_NeedsPrestige_UntilEnoughPrestiges()
    {
        UpgradeData _upgrade = UpgradeTestUtil.CreateUpgrade("unlock_stage_4", 1, 10);
        UpgradeTestUtil.SetRequiredPrestiges(_upgrade, 1);
        UpgradeService _service = CreateService(_upgrade);

        Assert.AreEqual(UpgradeNodeState.NeedsPrestige, UpgradeNodeStateResolver.Resolve(_service, _upgrade, 1000, 0));
        Assert.AreEqual(UpgradeNodeState.Affordable, UpgradeNodeStateResolver.Resolve(_service, _upgrade, 1000, 1));
    }

    [Test]
    public void Resolve_LockedStaysHidden_EvenIfPrestigeShort()
    {
        UpgradeData _root = UpgradeTestUtil.CreateUpgrade("root");
        UpgradeData _child = UpgradeTestUtil.CreateUpgrade("child", 1, 10, _root);
        UpgradeTestUtil.SetRequiredPrestiges(_child, 1);
        UpgradeService _service = CreateService(_root, _child);

        Assert.AreEqual(UpgradeNodeState.Hidden, UpgradeNodeStateResolver.Resolve(_service, _child, 1000, 0));
    }

    [Test]
    public void Resolve_NeedsPreviousStage_BeforePrestigeAndCost()
    {
        // 앞 스테이지가 안 열렸으면 환생 횟수·비용보다 그걸 먼저 알려준다.
        UpgradeData _upgrade = UpgradeTestUtil.CreateUpgrade("unlock_stage_5", 1, 10);
        UpgradeTestUtil.SetRequiredPrestiges(_upgrade, 1);
        UpgradeService _service = CreateService(_upgrade);

        Assert.AreEqual(UpgradeNodeState.NeedsPreviousStage, UpgradeNodeStateResolver.Resolve(_service, _upgrade, 1000, 0, false));
        Assert.AreEqual(UpgradeNodeState.NeedsPrestige, UpgradeNodeStateResolver.Resolve(_service, _upgrade, 1000, 0, true));
        Assert.AreEqual(UpgradeNodeState.Affordable, UpgradeNodeStateResolver.Resolve(_service, _upgrade, 1000, 1, true));
    }

    [Test]
    public void Resolve_OwnedStageUnlock_NotBlockedByPreviousStage()
    {
        // 순서 규칙이 생기기 전 세이브에서 이미 산 해금은 그대로 보인다.
        UpgradeData _upgrade = UpgradeTestUtil.CreateUpgrade("unlock_stage_5", 1, 10);
        UpgradeService _service = CreateService(_upgrade);
        UpgradeTestUtil.SetLevel(_service, _upgrade, 1);

        Assert.AreEqual(UpgradeNodeState.Maxed, UpgradeNodeStateResolver.Resolve(_service, _upgrade, 0, 0, false));
    }

    private UpgradeService CreateService(params UpgradeData[] _upgrades)
    {
        return new UpgradeService(UpgradeTestUtil.CreateCatalog(null, _upgrades), _wallet);
    }

    // Tab 강화창: 한 번 산 카드(Owned)도 다 사기 전까지는 돈이 되면 또 살 수 있어야 한다(전에는 1에서 멈춤).
    [Test]
    public void ForCard_OwnedAndAffordable_IsAffordable()
    {
        Assert.AreEqual(UpgradeNodeState.Affordable, UpgradeNodeStateResolver.ForCard(UpgradeNodeState.Owned, true));
    }

    [Test]
    public void ForCard_OwnedNotAffordable_IsTooExpensive()
    {
        Assert.AreEqual(UpgradeNodeState.TooExpensive, UpgradeNodeStateResolver.ForCard(UpgradeNodeState.Owned, false));
    }

    [Test]
    public void ForCard_OtherStates_Unchanged()
    {
        Assert.AreEqual(UpgradeNodeState.Maxed, UpgradeNodeStateResolver.ForCard(UpgradeNodeState.Maxed, true));
        Assert.AreEqual(UpgradeNodeState.Hidden, UpgradeNodeStateResolver.ForCard(UpgradeNodeState.Hidden, true));
        Assert.AreEqual(UpgradeNodeState.NeedsPrestige, UpgradeNodeStateResolver.ForCard(UpgradeNodeState.NeedsPrestige, true));
        Assert.AreEqual(UpgradeNodeState.TooExpensive, UpgradeNodeStateResolver.ForCard(UpgradeNodeState.TooExpensive, false));
    }
}
