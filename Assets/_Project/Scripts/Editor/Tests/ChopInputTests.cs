using NUnit.Framework;

// 베기 방식: 누르고 있기(처음 값)와 한 번 눌러 계속 베기.
public class ChopInputTests
{
    [Test]
    public void Hold_SwingsOnlyWhilePressed()
    {
        ChopInput _input = new();
        _input.Press(false);

        Assert.IsTrue(_input.IsSwinging(false, true));
        Assert.IsFalse(_input.IsSwinging(false, false));
    }

    [Test]
    public void Toggle_KeepsSwingingUntilPressedAgain()
    {
        ChopInput _input = new();
        _input.Press(true);
        Assert.IsTrue(_input.IsSwinging(true, false));

        _input.Press(true);
        Assert.IsFalse(_input.IsSwinging(true, false));
    }

    // 메뉴를 열어 멈춘 뒤 첫 클릭은 "끄기"가 아니라 다시 "켜기"여야 한다.
    [Test]
    public void Stop_MakesTheNextPressStartAgain()
    {
        ChopInput _input = new();
        _input.Press(true);
        _input.Stop();
        Assert.IsFalse(_input.IsSwinging(true, false));

        _input.Press(true);
        Assert.IsTrue(_input.IsSwinging(true, false));
    }

    // 계속 베는 중에 설정을 누르고 있기로 바꾸면 저절로 휘두르지 않는다.
    [Test]
    public void SwitchingToHold_StopsAutoSwing()
    {
        ChopInput _input = new();
        _input.Press(true);

        Assert.IsFalse(_input.IsSwinging(false, false));
    }
}
