using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 협동 강화창의 노드 자리 계산: 갈래(시작 노드)마다 옆으로 나란히, 다음 강화는 밑에서 위로 한 칸씩.
public class UpgradeTreeLayoutTests
{
    private readonly List<UpgradeData> _created = new();

    [TearDown]
    public void TearDown()
    {
        foreach (UpgradeData _upgrade in _created)
        {
            Object.DestroyImmediate(_upgrade);
        }

        _created.Clear();
    }

    private UpgradeData Create(string _id, params UpgradeData[] _prerequisites)
    {
        UpgradeData _upgrade = UpgradeTestUtil.CreateUpgrade(_id, 1, 10, _prerequisites);
        _created.Add(_upgrade);
        return _upgrade;
    }

    [Test]
    public void Roots_SitOnBottomRow_SideBySide()
    {
        UpgradeData _a = Create("a");
        UpgradeData _b = Create("b");

        Dictionary<UpgradeData, Vector2Int> _cells = UpgradeTreeLayout.Compute(new[] { _a, _b });

        Assert.AreEqual(new Vector2Int(0, 0), _cells[_a]);
        Assert.AreEqual(new Vector2Int(1, 0), _cells[_b]);
    }

    [Test]
    public void Child_GoesOneRowUp_InParentColumn()
    {
        UpgradeData _a = Create("a");
        UpgradeData _a2 = Create("a2", _a);
        UpgradeData _a3 = Create("a3", _a2);

        Dictionary<UpgradeData, Vector2Int> _cells = UpgradeTreeLayout.Compute(new[] { _a, _a2, _a3 });

        Assert.AreEqual(new Vector2Int(0, 1), _cells[_a2]);
        Assert.AreEqual(new Vector2Int(0, 2), _cells[_a3]);
    }

    [Test]
    public void TwoChildrenOnSameRow_WidenTheBranch_NextBranchMovesRight()
    {
        UpgradeData _a = Create("a");
        UpgradeData _left = Create("left", _a);
        UpgradeData _right = Create("right", _a);
        UpgradeData _b = Create("b");

        Dictionary<UpgradeData, Vector2Int> _cells = UpgradeTreeLayout.Compute(new[] { _a, _left, _right, _b });

        Assert.AreEqual(new Vector2Int(0, 1), _cells[_left]);
        Assert.AreEqual(new Vector2Int(1, 1), _cells[_right]);
        Assert.AreEqual(new Vector2Int(2, 0), _cells[_b]);
    }

    [Test]
    public void ChildListedBeforeParent_StillAboveParent()
    {
        UpgradeData _a = Create("a");
        UpgradeData _a2 = Create("a2", _a);

        Dictionary<UpgradeData, Vector2Int> _cells = UpgradeTreeLayout.Compute(new[] { _a2, _a });

        Assert.AreEqual(new Vector2Int(0, 0), _cells[_a]);
        Assert.AreEqual(new Vector2Int(0, 1), _cells[_a2]);
    }

    [Test]
    public void PrerequisiteOutsideList_TreatedAsRoot()
    {
        UpgradeData _outside = Create("outside");
        UpgradeData _a = Create("a", _outside);

        Dictionary<UpgradeData, Vector2Int> _cells = UpgradeTreeLayout.Compute(new[] { _a });

        Assert.AreEqual(new Vector2Int(0, 0), _cells[_a]);
    }

    [Test]
    public void Cycle_DoesNotHang()
    {
        UpgradeData _a = Create("a");
        UpgradeData _b = Create("b", _a);
        UpgradeTestUtil.SetPrerequisites(_a, _b);

        Dictionary<UpgradeData, Vector2Int> _cells = UpgradeTreeLayout.Compute(new[] { _a, _b });

        Assert.AreEqual(2, _cells.Count);
    }
}
