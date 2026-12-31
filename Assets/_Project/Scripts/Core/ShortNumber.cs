using System.Globalization;

// 골드·목재·가격처럼 크게 자라는 수를 짧게 쓴다. 1,000부터 1.24K / 18.8K / 188K / 1.25M / 1.5B처럼 숫자 세 자리만 보인다.
// 한 그루씩 오르는 게 보여야 하는 나무 수에는 쓰지 않는다.
public static class ShortNumber
{
    private const long THOUSAND = 1_000L;
    private const int SHOWN_DIGITS = 1_000;
    private static readonly string[] SUFFIXES = { "", "K", "M", "B", "T" };

    /// <summary>가진 양. 안 보이는 자리는 버린다(1,999,999 → 1.99M).</summary>
    public static string Format(long _value)
    {
        return _value < 0 ? "-" + Shorten(-_value, false) : Shorten(_value, false);
    }

    /// <summary>가격. 안 보이는 자리는 올린다(1,069,200 → 1.07M). 보이는 골드가 가격 이상이면 꼭 살 수 있다.</summary>
    public static string FormatCost(long _value)
    {
        return Shorten(_value, true);
    }

    private static string Shorten(long _value, bool _isRoundedUp)
    {
        // 정수로만 자른다(실수 오차로 1.15M이 1.14M이 되지 않게). 세 자리만 남기고 나머지는 버리거나 올린다.
        long _step = 1;
        while (_value / _step >= SHOWN_DIGITS)
        {
            _step *= 10;
        }

        long _shown = _isRoundedUp && _value % _step != 0 ? (_value / _step + 1) * _step : _value / _step * _step;
        long _unit = 1;
        int _index = 0;
        while (_index < SUFFIXES.Length - 1 && _shown / _unit >= THOUSAND)
        {
            _unit *= THOUSAND;
            _index++;
        }

        return ((decimal)_shown / _unit).ToString("0.##", CultureInfo.InvariantCulture) + SUFFIXES[_index];
    }
}
