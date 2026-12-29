using UnityEngine;

// 스테이지의 나무 2종 중 어느 쪽을 이 자리에 놓을지 고른다. 오브젝트를 만들지 않는 순수 계산.
// 플레이어가 시작하는 가운데는 첫 번째(쉬운) 나무, 맵 바깥 테두리 구역은 두 번째(단단한) 나무다.
// 테두리 구역은 네 변 모두 같은 두께이고, 그 넓이가 맵 넓이의 ratio가 되게 두께를 정한다.
// 경계는 노이즈로 구불거리게 해서 반듯한 네모 띠로 보이지 않게 한다.
public static class StageTreePicker
{
    // 경계 굴곡 노이즈의 주파수(1m당). 작을수록 크게 굽이친다.
    private const float WOBBLE_FREQUENCY = 0.15f;

    /// <summary>
    /// 이 자리가 바깥 테두리 구역(두 번째 나무)이면 true.
    /// ratio: 테두리 구역 넓이 비율(0~1). borderWobble: 경계가 안팎으로 구불거리는 정도(m). seed가 같으면 결과도 같다.
    /// </summary>
    public static bool IsSecondary(Vector3 _position, Bounds _area, float _ratio, float _borderWobble, int _seed)
    {
        if (_ratio <= 0f)
        {
            return false;
        }

        if (_ratio >= 1f)
        {
            return true;
        }

        // 가장 가까운 맵 가장자리까지의 거리
        float _dx = _area.extents.x - Mathf.Abs(_position.x - _area.center.x);
        float _dz = _area.extents.z - Mathf.Abs(_position.z - _area.center.z);
        float _edgeDistance = Mathf.Min(_dx, _dz);

        float _seedOffset = (_seed % 1000) * 0.731f;
        float _wobble = (Mathf.PerlinNoise(_position.x * WOBBLE_FREQUENCY + _seedOffset, _position.z * WOBBLE_FREQUENCY) - 0.5f) * 2f * _borderWobble;

        return _edgeDistance < BorderThickness(_area.size.x, _area.size.z, _ratio) + _wobble;
    }

    /// <summary>
    /// 가로 width, 세로 height 맵에서 네 변에 같은 두께 t의 띠를 둘렀을 때 띠 넓이가 ratio가 되는 t.
    /// (width - 2t)(height - 2t) = (1 - ratio) * width * height 를 t에 대해 푼 값.
    /// </summary>
    public static float BorderThickness(float _width, float _height, float _ratio)
    {
        float _sum = _width + _height;
        return (_sum - Mathf.Sqrt(_sum * _sum - 4f * _ratio * _width * _height)) / 4f;
    }
}
