using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 땅 소품 칸 목록: 칸마다 한 번만 만들고(소품은 바뀌지 않는다), 예산 안에서만 만들며, 멀어지면 버린다.
public class GroundPropCacheTests
{
    private int _buildCount;

    [SetUp]
    public void SetUp()
    {
        // NUnit은 한 인스턴스로 모든 테스트를 돌리므로 매번 센다.
        _buildCount = 0;
    }

    private void Build(int _chunk, List<Matrix4x4>[] _perKind)
    {
        _buildCount++;
        _perKind[0].Add(Matrix4x4.Translate(new Vector3(_chunk, 0f, 0f)));
    }

    [Test]
    public void TryPrepare_BuildsOnce_SpendsBudget()
    {
        var _cache = new GroundPropCache(1);
        int _budget = 5;

        Assert.IsTrue(_cache.TryPrepare(3, ref _budget, Build));
        Assert.IsTrue(_cache.TryPrepare(3, ref _budget, Build));

        Assert.AreEqual(1, _buildCount);
        Assert.AreEqual(4, _budget);
        Assert.IsTrue(_cache.TryGet(3, out List<Matrix4x4>[] _perKind));
        Assert.AreEqual(1, _perKind[0].Count);
    }

    [Test]
    public void TryPrepare_NoBudget_NotBuilt()
    {
        var _cache = new GroundPropCache(1);
        int _budget = 0;

        Assert.IsFalse(_cache.TryPrepare(3, ref _budget, Build));
        Assert.AreEqual(0, _buildCount);
    }

    [Test]
    public void ReleaseWhere_DropsChunk_ThenRebuilds()
    {
        var _cache = new GroundPropCache(1);
        int _budget = 5;
        _cache.TryPrepare(3, ref _budget, Build);

        _cache.ReleaseWhere(_chunk => _chunk == 3);

        Assert.IsFalse(_cache.TryGet(3, out _));
        _cache.TryPrepare(3, ref _budget, Build);
        Assert.AreEqual(2, _buildCount);
        Assert.IsTrue(_cache.TryGet(3, out List<Matrix4x4>[] _perKind));
        Assert.AreEqual(1, _perKind[0].Count, "다시 쓴 목록은 비워져 있어야 한다");
    }
}
