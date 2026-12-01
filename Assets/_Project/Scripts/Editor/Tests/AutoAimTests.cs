using NUnit.Framework;
using UnityEngine;

// 자동 조준: 앞에 맞을 대상이 없으면 가장 가까운 대상 쪽으로 돈다.
public class AutoAimTests
{
    private static void AssertDirection(Vector3 _expected, Vector3 _actual)
    {
        Assert.Less(Vector3.Distance(_expected, _actual), 0.001f, $"기대 {_expected}, 실제 {_actual}");
    }

    [Test]
    public void TargetAhead_KeepsFacing()
    {
        Vector3 _result = AutoAim.Choose(Vector3.zero, Vector3.forward, true, new[] { new Vector3(1f, 0f, 0f) });

        AssertDirection(Vector3.forward, _result);
    }

    [Test]
    public void NoTargetAhead_TurnsToNearest()
    {
        Vector3[] _candidates = { new Vector3(0f, 0f, -2f), new Vector3(1f, 0f, 0f) };

        Vector3 _result = AutoAim.Choose(Vector3.zero, Vector3.forward, false, _candidates);

        AssertDirection(Vector3.right, _result);
    }

    [Test]
    public void NoCandidates_KeepsFacing()
    {
        Vector3 _result = AutoAim.Choose(Vector3.zero, Vector3.forward, false, new Vector3[0]);

        AssertDirection(Vector3.forward, _result);
    }

    [Test]
    public void DirectionIsFlat()
    {
        Vector3 _result = AutoAim.Choose(new Vector3(0f, 1f, 0f), Vector3.forward, false, new[] { new Vector3(-1f, 0f, 0f) });

        AssertDirection(Vector3.left, _result);
    }

    [Test]
    public void CandidateAtOrigin_IsSkipped()
    {
        Vector3[] _candidates = { Vector3.zero, new Vector3(0f, 0f, -1f) };

        Vector3 _result = AutoAim.Choose(Vector3.zero, Vector3.forward, false, _candidates);

        AssertDirection(Vector3.back, _result);
    }
}
