using System.Collections.Generic;
using NUnit.Framework;

// 가방이 가득 차도 유물 나무(씨앗)는 벨 수 있고, 숲 나무는 벨 수 없다.
public class FullBagTargetsTests
{
    [Test]
    public void KeepRelics_MixedTrees_KeepsOnlyRelics()
    {
        var _forest = new FakeForest();
        _forest.RelicList.Add(7);
        _forest.RelicList.Add(30);
        var _trees = new List<int> { 3, 7, 12, 30 };

        Assert.That(FullBagTargets.KeepRelics(_forest, _trees), Is.True);
        Assert.That(_trees, Is.EqualTo(new[] { 7, 30 }));
    }

    [Test]
    public void KeepRelics_NoRelicInReach_LeavesNothing()
    {
        var _forest = new FakeForest();
        _forest.RelicList.Add(7);
        var _trees = new List<int> { 3, 12 };

        Assert.That(FullBagTargets.KeepRelics(_forest, _trees), Is.False);
        Assert.That(_trees, Is.Empty);
    }

    [Test]
    public void KeepRelics_EmptySwing_IsFalse()
    {
        Assert.That(FullBagTargets.KeepRelics(new FakeForest(), new List<int>()), Is.False);
    }
}
