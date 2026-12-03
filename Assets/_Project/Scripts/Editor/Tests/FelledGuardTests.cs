using NUnit.Framework;

// 서버에서 나무 한 그루의 쓰러짐을 한 번만 알리게 막는 표시.
public class FelledGuardTests
{
    [Test]
    public void SameTree_MarkedOnce()
    {
        var _g = new FelledGuard();
        Assert.IsTrue(_g.TryMark(3));
        Assert.IsFalse(_g.TryMark(3));
        Assert.IsTrue(_g.TryMark(4));
    }

    [Test]
    public void Clear_AllowsAgain()
    {
        var _g = new FelledGuard();
        _g.TryMark(3);
        _g.Clear();
        Assert.IsTrue(_g.TryMark(3));
    }
}
