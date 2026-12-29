using System.Globalization;

// 좁은 칸(목재 표시, 노드 비용)에 들어가게 큰 수를 줄여 쓴다. 100만 미만은 쉼표, 그 위는 1.25M / 1.5B처럼.
// 소수 둘째 자리 아래는 버린다(1,999,999 → 1.99M). 정확한 값은 툴팁에 그대로 보인다.
public static class ShortNumber
{
    private const long MILLION = 1_000_000L;
    private const long BILLION = 1_000_000_000L;
    private const long TRILLION = 1_000_000_000_000L;

    public static string Format(long _value)
    {
        if (_value < 0)
        {
            return "-" + Format(-_value);
        }

        if (_value < MILLION)
        {
            return _value.ToString("N0", CultureInfo.InvariantCulture);
        }

        long _unit;
        string _suffix;
        if (_value >= TRILLION)
        {
            _unit = TRILLION;
            _suffix = "T";
        }
        else if (_value >= BILLION)
        {
            _unit = BILLION;
            _suffix = "B";
        }
        else
        {
            _unit = MILLION;
            _suffix = "M";
        }

        // 정수 나눗셈으로 소수 둘째 자리까지 자른다(실수 오차로 1.15M이 1.14M이 되지 않게).
        long _hundredths = _value / (_unit / 100);
        decimal _shown = _hundredths / 100m;
        return _shown.ToString("0.##", CultureInfo.InvariantCulture) + _suffix;
    }
}
