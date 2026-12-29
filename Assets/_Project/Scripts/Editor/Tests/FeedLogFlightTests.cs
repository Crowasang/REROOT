using NUnit.Framework;
using UnityEngine;

// 분쇄기에 넣는 통나무 비행(순수 계산): 기다렸다 출발해 포물선으로 솟고, 투입구에 닿으면 끝난다.
public class FeedLogFlightTests
{
    private static readonly Vector3 FROM = new(0f, 1f, 0f);
    private static readonly Vector3 TO = new(4f, 3f, 0f);

    private static FeedLogFlight Create()
    {
        return new FeedLogFlight(FROM, TO, Quaternion.identity, Vector3.one * 2f, 0.3f, 10f, 0.6f, 1.2f, 0.35f);
    }

    [Test]
    public void BeforeStart_IsNotDrawn()
    {
        FeedLogFlight _flight = Create();

        Assert.IsFalse(_flight.TryGetMatrix(9.9f, out _));
        Assert.IsFalse(_flight.IsDone(9.9f));
    }

    [Test]
    public void Start_IsAtBackAndSmall()
    {
        Assert.IsTrue(Create().TryGetMatrix(10f, out Matrix4x4 _matrix));

        Assert.AreEqual(0f, Vector3.Distance(FROM, _matrix.GetPosition()), 0.001f);
        Assert.AreEqual(0.6f, _matrix.lossyScale.x, 0.001f);
    }

    [Test]
    public void Middle_RisesOverStraightLineAtFullSize()
    {
        Create().TryGetMatrix(10.3f, out Matrix4x4 _matrix);

        Vector3 _position = _matrix.GetPosition();
        Assert.AreEqual(2f, _position.x, 0.001f);
        // 출발 높이 1 + 솟는 높이 1.2 + 높이 차이 2의 3/4
        Assert.AreEqual(3.7f, _position.y, 0.001f);
        Assert.AreEqual(2f, _matrix.lossyScale.x, 0.001f);
    }

    [Test]
    public void End_ReachesTargetAndIsDone()
    {
        FeedLogFlight _flight = Create();
        _flight.TryGetMatrix(10.6f, out Matrix4x4 _matrix);

        Assert.AreEqual(0f, Vector3.Distance(TO, _matrix.GetPosition()), 0.001f);
        Assert.IsFalse(_flight.IsDone(10.5f));
        Assert.IsTrue(_flight.IsDone(10.61f));
    }
}
