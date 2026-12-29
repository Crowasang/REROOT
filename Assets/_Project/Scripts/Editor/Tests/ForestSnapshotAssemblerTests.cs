using System.Collections.Generic;
using NUnit.Framework;

// 중간 참가 스냅샷 조각 모으기: 순서가 섞여도 맞게 잇고, 다른 seed 조각은 버리고, 모이는 동안 온 타격은 보관한다.
public class ForestSnapshotAssemblerTests
{
    [Test]
    public void Assembler_PartsOutOfOrder_CombineInOrder()
    {
        var _assembler = new ForestSnapshotAssembler();
        _assembler.Begin(7, 3);

        Assert.IsTrue(_assembler.AddPart(7, 2, new byte[] { 5 }));
        Assert.IsTrue(_assembler.AddPart(7, 0, new byte[] { 1, 2 }));
        Assert.IsFalse(_assembler.IsComplete);
        Assert.IsTrue(_assembler.AddPart(7, 1, new byte[] { 3, 4 }));

        Assert.IsTrue(_assembler.IsComplete);
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5 }, _assembler.Combine());
    }

    [Test]
    public void Assembler_OtherSeed_Discarded()
    {
        var _assembler = new ForestSnapshotAssembler();
        _assembler.Begin(1, 2);
        _assembler.AddPart(1, 0, new byte[] { 9 });

        // REROOT로 seed가 바뀌면 새 seed 조각만 모은다.
        _assembler.Begin(2, 2);
        Assert.IsFalse(_assembler.AddPart(1, 1, new byte[] { 9 }));
        Assert.IsFalse(_assembler.IsComplete);
        Assert.IsTrue(_assembler.AddPart(2, 0, new byte[] { 1 }));
        Assert.IsTrue(_assembler.AddPart(2, 1, new byte[] { 2 }));

        CollectionAssert.AreEqual(new byte[] { 1, 2 }, _assembler.Combine());
    }

    [Test]
    public void Assembler_HitsBeforeComplete_AppliedAfter()
    {
        var _assembler = new ForestSnapshotAssembler();
        _assembler.Begin(3, 2);
        _assembler.AddPart(3, 0, new byte[] { 1 });

        _assembler.QueueHit(10, 2, false);
        _assembler.QueueHit(11, 5, true);
        _assembler.AddPart(3, 1, new byte[] { 2 });

        IReadOnlyList<(int Index, int Damage, bool IsCritical)> _hits = _assembler.TakeQueuedHits();
        Assert.AreEqual(2, _hits.Count);
        Assert.AreEqual((10, 2, false), _hits[0]);
        Assert.AreEqual((11, 5, true), _hits[1]);
        Assert.AreEqual(0, _assembler.TakeQueuedHits().Count);
    }

    [Test]
    public void Pack_Split_Unpack_RoundTrip()
    {
        byte[] _bits = new byte[10_000];
        new System.Random(1).NextBytes(_bits);
        var _damaged = new Dictionary<int, int> { { 4, 3 }, { 99_999, 1 } };

        byte[] _blob = ForestSnapshotAssembler.Pack(_bits, _damaged);
        List<byte[]> _parts = ForestSnapshotAssembler.Split(_blob, 4096);
        Assert.AreEqual(3, _parts.Count);

        var _assembler = new ForestSnapshotAssembler();
        _assembler.Begin(5, _parts.Count);
        for (int _i = _parts.Count - 1; _i >= 0; _i--)
        {
            _assembler.AddPart(5, _i, _parts[_i]);
        }

        Assert.IsTrue(ForestSnapshotAssembler.TryUnpack(_assembler.Combine(), out byte[] _bitsOut, out Dictionary<int, int> _damagedOut));
        CollectionAssert.AreEqual(_bits, _bitsOut);
        CollectionAssert.AreEquivalent(_damaged, _damagedOut);
    }
}
