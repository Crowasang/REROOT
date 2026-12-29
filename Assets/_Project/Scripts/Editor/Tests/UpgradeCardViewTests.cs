using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 분쇄기가 가는 동안 골드가 계속 바뀌어도 달라지지 않은 카드는 다시 그리지 않는다.
public class UpgradeCardViewTests
{
    private const string PANEL_PATH = "Assets/_Project/Prefabs/UI/CoopUpgradePanel.prefab";

    private GameObject _panel;
    private UpgradeCardView _card;

    [SetUp]
    public void SetUp()
    {
        _panel = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PANEL_PATH));
        _card = _panel.GetComponentInChildren<UpgradeCardView>(true);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(_panel);
    }

    [Test]
    public void SetState_FirstTime_Draws()
    {
        Assert.IsTrue(_card.SetState(UpgradeNodeState.Hidden, 0, -1, false, null));
    }

    [Test]
    public void SetState_SameValues_DoesNotRedraw()
    {
        _card.SetState(UpgradeNodeState.Affordable, 1, 300, true, null);

        Assert.IsFalse(_card.SetState(UpgradeNodeState.Affordable, 1, 300, true, null));
    }

    [Test]
    public void SetState_AnyValueChanged_Redraws()
    {
        _card.SetState(UpgradeNodeState.Affordable, 1, 300, true, null);

        Assert.IsTrue(_card.SetState(UpgradeNodeState.Affordable, 2, 300, true, null));
        Assert.IsTrue(_card.SetState(UpgradeNodeState.Affordable, 2, 450, true, null));
        Assert.IsTrue(_card.SetState(UpgradeNodeState.Affordable, 2, 450, false, null));
        Assert.IsTrue(_card.SetState(UpgradeNodeState.Maxed, 2, 450, false, null));
        Assert.IsTrue(_card.SetState(UpgradeNodeState.Maxed, 2, 450, false, _card.Data));
    }
}
