using System;
using System.Text.RegularExpressions;

// 그래픽 품질마다 렌더 값을 정한다(순수). High는 렌더 파이프라인 에셋에 적힌 값 그대로다(해상도만 줄 수를 묶는다).
public static class GraphicsQualityPolicy
{
    // 이보다 그래픽 메모리가 작으면 처음 켤 때 낮음으로 시작한다.
    private const int LOW_MEMORY_MB = 2500;
    private const int VENDOR_INTEL = 0x8086;
    private const int VENDOR_AMD = 0x1002;
    // 그리는 줄 수 상한. GPU 부담은 그리는 점 수를 따라가서, 4K 모니터에서 그대로 그리면 1080p의 네 배를 그린다.
    private const int HIGH_LINES = 1440;
    private const int MEDIUM_LINES = 1080;
    private const int LOW_LINES = 720;

    /// <summary>세이브에 고른 값이 없을 때의 품질. 내장 그래픽이거나 그래픽 메모리가 작으면 낮음.</summary>
    public static GraphicsQuality Default(int _graphicsMemoryMb, int _vendorId, string _name)
    {
        bool _isSmall = _graphicsMemoryMb > 0 && _graphicsMemoryMb < LOW_MEMORY_MB;
        return _isSmall || IsIntegrated(_vendorId, _name ?? string.Empty) ? GraphicsQuality.Low : GraphicsQuality.High;
    }

    /// <summary>화면 해상도에 곱하는 비율. 낮출수록 GPU가 가벼워진다(글자·UI는 그대로).</summary>
    public static float RenderScale(GraphicsQuality _quality, float _high, int _screenHeight)
    {
        (float _scale, int _lines) = _quality switch
        {
            GraphicsQuality.Low => (_high * 0.6f, LOW_LINES),
            GraphicsQuality.Medium => (_high * 0.85f, MEDIUM_LINES),
            _ => (_high, HIGH_LINES),
        };
        return _screenHeight > 0 ? Math.Min(_scale, (float)_lines / _screenHeight) : _scale;
    }

    // 내장 그래픽은 메인 메모리를 나눠 써서 메모리 크기로는 가려지지 않는다.
    private static bool IsIntegrated(int _vendorId, string _name)
    {
        return _vendorId switch
        {
            // 인텔 외장은 Arc A770·B580처럼 글자와 세 자리 숫자가 붙는다.
            VENDOR_INTEL => !Regex.IsMatch(_name, @"Arc.*\b[AB]\d{3}"),
            // AMD 외장은 RX·Pro가 붙는다. Vega 3~11은 RX가 붙어도 내장이다.
            VENDOR_AMD => Regex.IsMatch(_name, @"Vega (3|6|7|8|9|10|11)\b") || !Regex.IsMatch(_name, @"\b(RX|Pro)\b", RegexOptions.IgnoreCase),
            _ => false,
        };
    }

    /// <summary>그림자를 그리는 거리(m). 0이면 그림자가 없다.</summary>
    public static float ShadowDistance(GraphicsQuality _quality, float _high)
    {
        return _quality switch
        {
            GraphicsQuality.Low => 0f,
            GraphicsQuality.Medium => _high * 0.6f,
            _ => _high,
        };
    }

    public static int ShadowCascades(GraphicsQuality _quality, int _high) => _quality == GraphicsQuality.High ? _high : 1;

    public static int Msaa(GraphicsQuality _quality, int _high) => _quality == GraphicsQuality.High ? _high : 1;
}
