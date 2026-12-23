// 그래픽 품질마다 렌더 값을 정한다(순수). High는 렌더 파이프라인 에셋에 적힌 값 그대로다.
public static class GraphicsQualityPolicy
{
    // 이보다 그래픽 메모리가 작으면(내장 그래픽 등) 처음 켤 때 낮음으로 시작한다.
    private const int LOW_MEMORY_MB = 2500;

    /// <summary>세이브에 고른 값이 없을 때의 품질.</summary>
    public static GraphicsQuality Default(int _graphicsMemoryMb)
    {
        return _graphicsMemoryMb > 0 && _graphicsMemoryMb < LOW_MEMORY_MB ? GraphicsQuality.Low : GraphicsQuality.High;
    }

    /// <summary>화면 해상도에 곱하는 비율. 낮출수록 GPU가 가벼워진다(글자·UI는 그대로).</summary>
    public static float RenderScale(GraphicsQuality _quality, float _high)
    {
        return _quality switch
        {
            GraphicsQuality.Low => _high * 0.7f,
            GraphicsQuality.Medium => _high * 0.85f,
            _ => _high,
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
