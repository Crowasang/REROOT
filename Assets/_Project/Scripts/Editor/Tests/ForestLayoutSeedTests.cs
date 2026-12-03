using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 같은 seed면 어느 컴퓨터에서든 같은 숲 자리가 나오는지 확인한다(협동 모드).
public class ForestLayoutSeedTests
{
    private static List<Pose> Fill(int _seed)
    {
        List<Pose> _results = new();
        Bounds _area = new(Vector3.zero, new Vector3(10f, 0f, 10f));
        ForestLayout.FillGrid(_results, _area, 2f, 0.4f, true, null, 0f, new System.Random(_seed));
        return _results;
    }

    [Test]
    public void SameSeed_SamePoses()
    {
        List<Pose> _a = Fill(42);
        List<Pose> _b = Fill(42);

        Assert.AreEqual(_a.Count, _b.Count);
        for (int _i = 0; _i < _a.Count; _i++)
        {
            Assert.AreEqual(_a[_i].position, _b[_i].position);
            Assert.AreEqual(_a[_i].rotation, _b[_i].rotation);
        }
    }

    [Test]
    public void DifferentSeed_DifferentJitter()
    {
        List<Pose> _a = Fill(1);
        List<Pose> _b = Fill(2);

        Assert.AreEqual(_a.Count, _b.Count);
        Assert.AreNotEqual(_a[0].position, _b[0].position);
    }
}
