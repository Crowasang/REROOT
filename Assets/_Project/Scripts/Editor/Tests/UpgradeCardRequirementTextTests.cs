using NUnit.Framework;
using UnityEngine;

// 잠긴 카드 글자: 유물이 모자라 잠긴 씨앗 카드는 "Locked" 대신 필요한 유물 수를 보인다.
public class UpgradeCardRequirementTextTests
{
    private UpgradeData _upgrade;
    private UpgradeData _previous;

    [SetUp]
    public void SetUp()
    {
        _previous = UpgradeTestUtil.CreateUpgrade("prev");
        _upgrade = UpgradeTestUtil.CreateUpgrade("next", 10, 10, _previous);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_upgrade);
        Object.DestroyImmediate(_previous);
    }

    [Test]
    public void NeedsRelics_ShowsRelicCount()
    {
        UpgradeTestUtil.SetRequiredRelics(_upgrade, 6);

        string _text = UpgradeCardView.RequirementText(_upgrade, null, UpgradeNodeState.NeedsRelics, null);

        Assert.AreEqual("Needs 6 relics", _text);
    }

    [Test]
    public void Hidden_WithRequirement_ShowsRequires()
    {
        string _text = UpgradeCardView.RequirementText(_upgrade, _previous, UpgradeNodeState.Hidden, null);

        Assert.AreEqual(string.Format(UpgradeCardView.REQUIRES_FORMAT, _previous.DisplayName), _text);
    }

    [Test]
    public void Hidden_NoRequirement_ShowsLocked()
    {
        string _text = UpgradeCardView.RequirementText(_upgrade, null, UpgradeNodeState.Hidden, null);

        Assert.AreEqual(UpgradeCardView.LOCKED_TEXT, _text);
    }

    [Test]
    public void Hidden_MaxedPrerequisitesRequired_ShowsMaxOut()
    {
        UpgradeTestUtil.SetRequiresMaxedPrerequisites(_upgrade, true);

        string _text = UpgradeCardView.RequirementText(_upgrade, _previous, UpgradeNodeState.Hidden, null);

        Assert.AreEqual(string.Format(UpgradeCardView.REQUIRES_MAXED_FORMAT, _previous.DisplayName), _text);
    }
}
