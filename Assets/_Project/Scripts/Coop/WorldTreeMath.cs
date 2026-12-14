using UnityEngine;

// 세계수 자리와 알림 거리 계산(순수 계산, WorldTreeMathTests).
public static class WorldTreeMath
{
    /// <summary>숲 북쪽 끝(시작 자리 정면)에서 안개 반지름만큼 더 간 곳. 안개 덩어리가 숲 끝(북쪽 벽)에 닿는다.</summary>
    public static Vector3 PositionFor(Bounds _forestArea, float _mistRadius)
    {
        return new Vector3(_forestArea.center.x, 0f, _forestArea.max.z + _mistRadius);
    }

    /// <summary>안개 경계에서 _warnDistance 안쪽까지 왔는지. 높이는 보지 않는다.</summary>
    public static bool IsNear(Vector3 _player, Vector3 _tree, float _mistRadius, float _warnDistance)
    {
        Vector2 _offset = new(_player.x - _tree.x, _player.z - _tree.z);
        float _reach = _mistRadius + _warnDistance;
        return _offset.sqrMagnitude < _reach * _reach;
    }
}
