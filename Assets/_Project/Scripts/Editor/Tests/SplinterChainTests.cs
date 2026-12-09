using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 파편 연쇄: 쓰러진 자리 둘레 나무를 치고, 그 파도에서 쓰러진 나무 자리에서 다음 파도가 퍼진다(_extraWaves번까지).
// 같은 나무를 쓰러진 뒤 다시 치지 않고, 친 횟수 상한에서 멈춘다.
public class SplinterChainTests
{
    // 1차원 줄 숲: 나무 i는 x = i에 서 있고, 반지름 1.1 안의 이웃만 찾는다. 체력 1이면 한 번에 쓰러진다.
    private sealed class LineForest
    {
        public readonly Dictionary<int, int> Hp = new();
        public readonly List<int> HitOrder = new();

        public LineForest(int _count, int _hp = 1)
        {
            for (int i = 0; i < _count; i++)
            {
                Hp[i] = _hp;
            }
        }

        public void Query(Vector3 _center, List<int> _results)
        {
            _results.Clear();
            foreach (KeyValuePair<int, int> _tree in Hp)
            {
                if (_tree.Value > 0 && Mathf.Abs(_tree.Key - _center.x) <= 1.1f)
                {
                    _results.Add(_tree.Key);
                }
            }
        }

        public SplinterHit Hit(int _index)
        {
            HitOrder.Add(_index);
            Hp[_index] -= 1;
            return new SplinterHit(Hp[_index] <= 0, new Vector3(_index, 0f, 0f));
        }
    }

    private static Vector3[] At(float _x) => new[] { new Vector3(_x, 0f, 0f) };

    [Test]
    public void Run_NoExtraWaves_HitsOnlyAroundStart()
    {
        LineForest _forest = new(10);

        int _hits = SplinterChain.Run(At(5f), 0, 100, _forest.Query, _forest.Hit);

        Assert.AreEqual(3, _hits);
        CollectionAssert.AreEquivalent(new[] { 4, 5, 6 }, _forest.HitOrder);
    }

    [Test]
    public void Run_OneExtraWave_SpreadsFromFelled()
    {
        LineForest _forest = new(10);

        SplinterChain.Run(At(5f), 1, 100, _forest.Query, _forest.Hit);

        CollectionAssert.AreEquivalent(new[] { 3, 4, 5, 6, 7 }, _forest.HitOrder);
    }

    [Test]
    public void Run_StopsAtMaxHits()
    {
        LineForest _forest = new(100);

        int _hits = SplinterChain.Run(At(50f), 50, 7, _forest.Query, _forest.Hit);

        Assert.AreEqual(7, _hits);
        Assert.AreEqual(7, _forest.HitOrder.Count);
    }

    [Test]
    public void Run_DoesNotRevisitFelled()
    {
        LineForest _forest = new(10);

        SplinterChain.Run(At(5f), 5, 100, _forest.Query, _forest.Hit);

        Assert.AreEqual(_forest.HitOrder.Count, new HashSet<int>(_forest.HitOrder).Count);
    }

    [Test]
    public void Run_StandingTreesDoNotSpread()
    {
        LineForest _forest = new(10, 5);

        SplinterChain.Run(At(5f), 3, 100, _forest.Query, _forest.Hit);

        CollectionAssert.AreEquivalent(new[] { 4, 5, 6 }, _forest.HitOrder);
    }

    [Test]
    public void Run_EmptyStart_Zero()
    {
        LineForest _forest = new(10);

        Assert.AreEqual(0, SplinterChain.Run(new Vector3[0], 3, 100, _forest.Query, _forest.Hit));
    }
}
