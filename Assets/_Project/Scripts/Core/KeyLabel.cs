using System.Linq;
using UnityEngine.InputSystem;

// 키 경로를 화면에 적는 짧은 이름으로 바꾼다(순수). 스킬 칸 구석에도 들어가야 하므로 길면 줄인다.
public static class KeyLabel
{
    public static string Of(string _path)
    {
        return _path switch
        {
            "<Mouse>/leftButton" => "LMB",
            "<Mouse>/rightButton" => "RMB",
            "<Mouse>/middleButton" => "MMB",
            "<Mouse>/backButton" => "Mouse 4",
            "<Mouse>/forwardButton" => "Mouse 5",
            "<Keyboard>/upArrow" => "Up",
            "<Keyboard>/downArrow" => "Down",
            "<Keyboard>/leftArrow" => "Left",
            "<Keyboard>/rightArrow" => "Right",
            _ => Shorten(InputControlPath.ToHumanReadableString(_path, InputControlPath.HumanReadableStringOptions.OmitDevice)),
        };
    }

    public static string Of(IKeyBindings _keys, KeyAction _action) => Of(_keys.PathOf(_action));

    /// <summary>움직이는 네 키. 모두 한 글자면 "WASD"처럼 붙여 쓰고, 아니면 띄운다.</summary>
    public static string Move(IKeyBindings _keys)
    {
        string[] _labels = new[] { KeyAction.Forward, KeyAction.Left, KeyAction.Back, KeyAction.Right }.Select(_action => Of(_keys, _action)).ToArray();
        return string.Join(_labels.All(_label => _label.Length == 1) ? string.Empty : " ", _labels);
    }

    private static string Shorten(string _name)
    {
        return _name.Replace("Left ", "L ").Replace("Right ", "R ").Replace("Control", "Ctrl").Replace("Numpad ", "Num ");
    }
}
