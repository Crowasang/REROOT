// 마우스 휠로 카메라 거리를 바꾸는 계산. 오브젝트를 만들지 않는 순수 계산.
public static class CameraZoom
{
    /// <summary>
    /// 휠을 위로(+) 굴리면 step만큼 가까워지고, 아래로(-) 굴리면 멀어진다. 휠 값의 크기는 장치마다 달라서 방향만 쓴다.
    /// 결과는 minDistance(가장 가까운 거리)와 maxDistance(가장 먼 거리) 사이로 자른다.
    /// </summary>
    public static float NextDistance(float _current, float _scroll, float _step, float _minDistance, float _maxDistance)
    {
        if (_scroll == 0f)
        {
            return _current;
        }

        float _next = _scroll > 0f ? _current - _step : _current + _step;
        if (_next < _minDistance)
        {
            return _minDistance;
        }

        return _next > _maxDistance ? _maxDistance : _next;
    }
}
