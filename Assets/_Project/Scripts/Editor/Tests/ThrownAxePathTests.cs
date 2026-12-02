using NUnit.Framework;
using UnityEngine;

// 날린 도끼의 길: 앞쪽 끝까지 날아갔다가 플레이어(돌아올 자리)로 돌아온다.
public class ThrownAxePathTests
{
    private static readonly Vector3 START = Vector3.zero;
    private static readonly Vector3 FAR = new(0f, 0f, 6f);
    private static readonly Vector3 BACK = new(1f, 0f, 0f);

    private static void Near(Vector3 _expected, Vector3 _actual)
    {
        Assert.Less(Vector3.Distance(_expected, _actual), 0.001f, $"기대 {_expected}, 실제 {_actual}");
    }

    [Test]
    public void Start_AtStart()
    {
        Near(START, ThrownAxePath.Position(START, FAR, BACK, 0f));
    }

    [Test]
    public void Half_AtFarEnd()
    {
        Near(FAR, ThrownAxePath.Position(START, FAR, BACK, 0.5f));
    }

    [Test]
    public void End_BackAtReturnPoint()
    {
        Near(BACK, ThrownAxePath.Position(START, FAR, BACK, 1f));
    }

    [Test]
    public void IsReturning_AfterHalf()
    {
        Assert.IsFalse(ThrownAxePath.IsReturning(0.49f));
        Assert.IsTrue(ThrownAxePath.IsReturning(0.51f));
    }
}
