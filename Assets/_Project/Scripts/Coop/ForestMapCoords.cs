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

    /// <summary>바라보는 방향(월드 Y 회전, 북쪽 0·시계 방향)을 지도 화살표 회전(UI Z, 반시계 방향)으로</summary>
    public static float YawToMap(float _yawDegrees)
    {
        return -_yawDegrees;
    }
}
