using NUnit.Framework;
using UnityEngine;

// 마우스 이동량 누적 보정: 같은 프레임에서 누적되어 오는 값에서 새로 늘어난 만큼만 꺼낸다.
public class LookDeltaFilterTests
{
    [Test]
    public void SameFrame_CumulativeValues_TotalIsLastValue()
    {
        LookDeltaFilter _filter = new();
        Vector2 _total = _filter.Increment(10, new Vector2(1f, 1f));
        _total += _filter.Increment(10, new Vector2(3f, 3f));
        Assert.AreEqual(new Vector2(3f, 3f), _total);
    }

    [Test]
    public void NewFrame_StartsFromZero()
    {
        LookDeltaFilter _filter = new();
        _filter.Increment(10, new Vector2(3f, 3f));
        Assert.AreEqual(new Vector2(2f, 0f), _filter.Increment(11, new Vector2(2f, 0f)));
    }

    [Test]
    public void SingleEvent_PassesThrough()
    {
        LookDeltaFilter _filter = new();
        Assert.AreEqual(new Vector2(-4f, 5f), _filter.Increment(1, new Vector2(-4f, 5f)));
    }

    [Test]
    public void Reset_ForgetsPreviousFrame()
    {
        LookDeltaFilter _filter = new();
        _filter.Increment(10, new Vector2(3f, 3f));
        _filter.Reset();
        Assert.AreEqual(new Vector2(3f, 3f), _filter.Increment(10, new Vector2(3f, 3f)));
    }
}
