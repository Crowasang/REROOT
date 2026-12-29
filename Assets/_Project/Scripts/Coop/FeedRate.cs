using UnityEngine;

// 분쇄기 넣기 속도(순수 계산). 가방이 커져도 가득 찬 가방을 _emptySeconds초 안에 비운다.
// 갈기에 따로 시간이 걸리므로 넣기는 빨리 끝나게 한다. 넣기 강화(FeedSpeed)는 배율로 더 빠르게 한다.
public static class FeedRate
{
    // 0초로 나누지 않게 하는 가장 짧은 시간
    private const float MIN_EMPTY_SECONDS = 0.05f;

    /// <summary>
    /// 1초에 넣을 목재 양. 가방 크기(넘치게 들었으면 넣기 시작한 양 _load) ÷ 비우는 시간 × 배율, 최소 _minPerSecond.
    /// 덜 찬 가방도 가득 찬 가방과 같은 속도로 넣는다.
    /// </summary>
    public static float PerSecond(int _capacity, int _load, float _emptySeconds, float _speedMultiplier, float _minPerSecond)
    {
        int _size = Mathf.Max(_capacity, _load);
        float _seconds = Mathf.Max(MIN_EMPTY_SECONDS, _emptySeconds);
        float _perSecond = _size / _seconds;
        return Mathf.Max(_minPerSecond, _perSecond) * Mathf.Max(0f, _speedMultiplier);
    }
}
