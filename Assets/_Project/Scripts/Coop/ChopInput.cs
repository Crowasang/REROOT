// 베기를 계속할지 정한다(순수). 누르고 있기면 버튼이 눌린 동안만, 한 번 눌러 계속 베기면 다시 누를 때까지 벤다.
public sealed class ChopInput
{
    private bool _isOn;

    /// <summary>베기 키를 눌렀다. 한 번 눌러 계속 베기(_isToggle)면 켜고 끈다.</summary>
    public void Press(bool _isToggle)
    {
        _isOn = _isToggle && !_isOn;
    }

    public bool IsSwinging(bool _isToggle, bool _isPressed)
    {
        return _isToggle ? _isOn : _isPressed;
    }

    /// <summary>메뉴를 여는 등 다른 이유로 멈췄다. 다음 누름은 다시 켜기다.</summary>
    public void Stop()
    {
        _isOn = false;
    }
}
