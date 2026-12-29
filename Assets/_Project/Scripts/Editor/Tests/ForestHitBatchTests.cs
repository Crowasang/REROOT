using System.Collections.Generic;
using NUnit.Framework;

// 나무 타격 묶음: 서버가 한 네트워크 틱 동안 모은 타격을 넣은 순서대로, 덩어리 크기만큼 나눠 꺼낸다.
// 피해와 치명타는 한 int로 묶는다(치명타면 ~피해).
public class ForestHitBatchTests
{
    private static List<(int index, int damage, bool critical)> DrainAll(ForestHitBatch _batch, List<int> _chunkSizes)
    {
        List<(int, int, bool)> _hits = new();
        while (_batch.TryDrainChunk(out int[] _indices, out int[] _packed))
        {
            _chunkSizes?.Add(_indices.Length);
            for (int i = 0; i < _indices.Length; i++)
            {
                ForestHitBatch.Unpack(_packed[i], out int _damage, out bool _critical);
                _hits.Add((_indices[i], _damage, _critical));
            }
        }

        return _hits;
    }

    [Test]
    public void Drain_KeepsOrder()
    {
        ForestHitBatch _batch = new(10);
        _batch.Add(5, 3, false);
        _batch.Add(2, 9, true);
        _batch.Add(5, 1, false);

        List<(int, int, bool)> _hits = DrainAll(_batch, null);

        CollectionAssert.AreEqual(new[] { (5, 3, false), (2, 9, true), (5, 1, false) }, _hits);
    }

    [Test]
    public void Drain_SplitsIntoChunks()
    {
        ForestHitBatch _batch = new(1000);
        for (int i = 0; i < 2500; i++)
        {
            _batch.Add(i, 1, false);
        }

        List<int> _sizes = new();
        List<(int index, int, bool)> _hits = DrainAll(_batch, _sizes);

        CollectionAssert.AreEqual(new[] { 1000, 1000, 500 }, _sizes);
        Assert.AreEqual(2499, _hits[2499].index);
        Assert.IsFalse(_batch.HasPending);
    }

    [Test]
    public void Clear_DropsPending()
    {
        ForestHitBatch _batch = new(10);
        _batch.Add(1, 1, false);

        _batch.Clear();

        Assert.IsFalse(_batch.HasPending);
        Assert.IsFalse(_batch.TryDrainChunk(out _, out _));
    }

    [Test]
    public void Drain_Empty_False()
    {
        ForestHitBatch _batch = new(10);

        Assert.IsFalse(_batch.TryDrainChunk(out _, out _));
    }

    [Test]
    public void Pack_RoundTripsZeroCritical()
    {
        ForestHitBatch.Unpack(ForestHitBatch.Pack(0, true), out int _damage, out bool _critical);

        Assert.AreEqual(0, _damage);
        Assert.IsTrue(_critical);
    }

    [Test]
    public void ChunkSizeBelowOne_UsesOne()
    {
        ForestHitBatch _batch = new(0);
        _batch.Add(1, 1, false);
        _batch.Add(2, 1, false);

        List<int> _sizes = new();
        DrainAll(_batch, _sizes);

        CollectionAssert.AreEqual(new[] { 1, 1 }, _sizes);
    }
}
