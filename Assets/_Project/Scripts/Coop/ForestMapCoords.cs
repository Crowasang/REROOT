using UnityEngine;

// 숲 지도 좌표 계산. 지도는 숲 칸 하나 = 픽셀 하나인 정사각 그림이고, x = 동쪽, y = 북쪽(위)이다.
public static class ForestMapCoords
{
    /// <summary>지도 한 변의 픽셀 수(숲 한 변의 칸 수)</summary>
    public static int SizeOf(Bounds _area, float _spacing)
    {
        return Mathf.Max(1, Mathf.RoundToInt(_area.size.x / _spacing));
    }

    /// <summary>칸 가운데 위치(x, z)가 지도에서 몇 번째 픽셀인지. 밖은 가장자리로 붙인다.</summary>
    public static Vector2Int PixelOf(Vector2 _cellCenter, Bounds _area, float _spacing)
    {
        int _last = SizeOf(_area, _spacing) - 1;
        int _x = Mathf.FloorToInt((_cellCenter.x - _area.min.x) / _spacing);
        int _y = Mathf.FloorToInt((_cellCenter.y - _area.min.z) / _spacing);
        return new Vector2Int(Mathf.Clamp(_x, 0, _last), Mathf.Clamp(_y, 0, _last));
    }

    /// <summary>월드 위치를 지도 안 0~1 좌표로(높이는 무시). 숲 밖은 가장자리로 붙인다.</summary>
    public static Vector2 NormalizedOf(Vector3 _world, Bounds _area)
    {
        float _x = (_world.x - _area.min.x) / Mathf.Max(0.0001f, _area.size.x);
        float _y = (_world.z - _area.min.z) / Mathf.Max(0.0001f, _area.size.z);
        return new Vector2(Mathf.Clamp01(_x), Mathf.Clamp01(_y));
    }

    /// <summary>처음 보여 줄 지도 한 변 길이(m). 벤 자리 반지름에 여백을 두고, 너무 작거나 숲보다 크지 않게 한다.</summary>
    public static float AutoViewSize(float _radius, float _minRadius, float _margin, float _areaSize)
    {
        return Mathf.Min(_areaSize, Mathf.Max(_minRadius, _radius * _margin) * 2f);
    }

    /// <summary>
    /// 지도에서 보여 줄 부분(0~1 지도 좌표). 자동 크기 이상이면 숲 가운데를 보고, 더 당길수록 내 쪽으로 옮긴다. 숲 밖은 보여 주지 않는다.
    /// </summary>
    public static Rect ViewOf(Vector3 _me, float _viewSize, float _autoSize, Bounds _area)
    {
        float _size = Mathf.Clamp(_viewSize / Mathf.Max(0.0001f, _area.size.x), 0.0001f, 1f);
        float _toMe = 1f - Mathf.Clamp01(_viewSize / Mathf.Max(0.0001f, _autoSize));
        Vector2 _center = Vector2.Lerp(new Vector2(0.5f, 0.5f), NormalizedOf(_me, _area), _toMe);
        float _half = _size * 0.5f;
        _center.x = Mathf.Clamp(_center.x, _half, 1f - _half);
        _center.y = Mathf.Clamp(_center.y, _half, 1f - _half);
        return new Rect(_center.x - _half, _center.y - _half, _size, _size);
    }

    /// <summary>지도 좌표를 보이는 부분 안 0~1 좌표로. 밖은 가장자리로 붙여 방향을 알려 준다.</summary>
    public static Vector2 ToView(Vector2 _normalized, Rect _view)
    {
        return new Vector2(
            Mathf.Clamp01((_normalized.x - _view.xMin) / _view.width),
            Mathf.Clamp01((_normalized.y - _view.yMin) / _view.height));
    }

    /// <summary>바라보는 방향(월드 Y 회전, 북쪽 0·시계 방향)을 지도 화살표 회전(UI Z, 반시계 방향)으로</summary>
    public static float YawToMap(float _yawDegrees)
    {
        return -_yawDegrees;
    }
}
