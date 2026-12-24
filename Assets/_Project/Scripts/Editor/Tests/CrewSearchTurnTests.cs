using NUnit.Framework;

// 일꾼 나무 찾기 차례: 한 프레임에 한 명만, 못 받은 일꾼은 다음 프레임에 받는다.
public class CrewSearchTurnTests
{
    [Test]
    public void TryTake_OnlyOnePerFrame()
    {
        var _turn = new CrewSearchTurn();

        Assert.IsTrue(_turn.TryTake(0));
        Assert.IsFalse(_turn.TryTake(0));
        Assert.IsFalse(_turn.TryTake(0));
    }

    [Test]
    public void TryTake_NextFrame_GivesTurnAgain()
    {
        var _turn = new CrewSearchTurn();
        _turn.TryTake(7);

        Assert.IsTrue(_turn.TryTake(8));
        Assert.IsFalse(_turn.TryTake(8));
    }
}
