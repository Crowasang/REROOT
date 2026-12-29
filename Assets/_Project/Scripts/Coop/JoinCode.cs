// 참가 코드 다듬기(순수 계산). Relay 참가 코드는 영문 대문자·숫자 6자다.
// 친구가 소문자로 적거나 사이에 공백·하이픈을 넣어도 같은 코드로 읽는다.
public static class JoinCode
{
    public const int LENGTH = 6;

    /// <summary>공백·하이픈을 빼고 대문자로 바꾼다. null이면 빈 문자열.</summary>
    public static string Normalize(string _input)
    {
        if (string.IsNullOrEmpty(_input))
        {
            return string.Empty;
        }

        System.Text.StringBuilder _builder = new(_input.Length);
        foreach (char _char in _input)
        {
            if (char.IsWhiteSpace(_char) || _char == '-')
            {
                continue;
            }

            _builder.Append(char.ToUpperInvariant(_char));
        }

        return _builder.ToString();
    }

    /// <summary>다듬은 코드가 영문 대문자·숫자 6자인지.</summary>
    public static bool IsValid(string _normalized)
    {
        if (_normalized == null || _normalized.Length != LENGTH)
        {
            return false;
        }

        foreach (char _char in _normalized)
        {
            bool _isUpper = _char >= 'A' && _char <= 'Z';
            bool _isDigit = _char >= '0' && _char <= '9';
            if (!_isUpper && !_isDigit)
            {
                return false;
            }
        }

        return true;
    }
}
