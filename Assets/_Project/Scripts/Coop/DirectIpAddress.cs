// 접속 화면에 적은 주소를 IP와 포트로 나눈다(순수 계산).
// IPv6 주소(콜론이 여러 개)는 지원하지 않는다: 마지막 콜론 뒤를 포트로 읽는다. IPv4 또는 호스트 이름만 쓴다.
// 비우면 이 컴퓨터(127.0.0.1), "주소:포트"면 둘로 나누고, 포트가 숫자가 아니면 기본 포트를 쓴다.
public static class DirectIpAddress
{
    public const string LOCAL_ADDRESS = "127.0.0.1";

    public static void Parse(string _input, ushort _defaultPort, out string _address, out ushort _port)
    {
        _port = _defaultPort;
        string _trimmed = _input?.Trim() ?? string.Empty;
        if (_trimmed.Length == 0)
        {
            _address = LOCAL_ADDRESS;
            return;
        }

        int _colon = _trimmed.LastIndexOf(':');
        if (_colon < 0)
        {
            _address = _trimmed;
            return;
        }

        _address = _trimmed.Substring(0, _colon).Trim();
        if (_address.Length == 0)
        {
            _address = LOCAL_ADDRESS;
        }

        if (ushort.TryParse(_trimmed.Substring(_colon + 1).Trim(), out ushort _parsed) && _parsed > 0)
        {
            _port = _parsed;
        }
    }
}
