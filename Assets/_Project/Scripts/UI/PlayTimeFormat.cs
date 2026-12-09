using System;

// 플레이 시간 글자(순수). 1시간 이상이면 "2h 05m", 아니면 "45m 03s". 초 아래는 버린다.
public static class PlayTimeFormat
{
    public static string Format(double _seconds)
    {
        long _total = (long)Math.Floor(Math.Max(0d, _seconds));
        long _hours = _total / 3600;
        long _minutes = _total % 3600 / 60;
        long _rest = _total % 60;
        return _hours > 0 ? $"{_hours}h {_minutes:00}m" : $"{_minutes}m {_rest:00}s";
    }
}
