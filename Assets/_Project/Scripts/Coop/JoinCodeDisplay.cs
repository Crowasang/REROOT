// 참가 코드를 화면에 그릴 글자(순수 계산). 방송 화면에 코드가 새지 않도록 기본은 글자 수만큼 *로 가린다.
public static class JoinCodeDisplay
{
    private const char MASK = '*';

    /// <summary>보이기를 켰으면 코드 그대로, 아니면 같은 길이의 *. 코드가 없으면 빈 문자열.</summary>
    public static string Format(string _code, bool _isRevealed)
    {
        if (string.IsNullOrEmpty(_code))
        {
            return string.Empty;
        }

        return _isRevealed ? _code : new string(MASK, _code.Length);
    }
}
