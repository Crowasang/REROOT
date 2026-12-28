using UnityEngine;

// 세계수가 쓰러지는 장면의 자리 계산(순수 계산). 마지막에 친 사람 쪽에서 올려다보며 찍고, 나무는 화면 오른쪽으로 쓰러진다.
// 그래서 나무 밑에 선 사람과 쓰러지는 나무가 한 화면에 보이고, 친 사람 쪽으로는 쓰러지지 않는다.
public static class WorldTreeFallStage
{
    // 이보다 나무 가운데에 가까우면(m) 방향을 정할 수 없다.
    private const float MIN_SIDE = 0.5f;

    /// <summary>카메라가 서는 쪽(세계수에서 바깥으로, 길이 1, 수평). 친 사람 자리를 모르면(나감) 숲 쪽.</summary>
    public static Vector3 Side(Vector3 _tree, Vector3? _planter)
    {
        if (!_planter.HasValue)
        {
            return Vector3.back;
        }

        Vector3 _offset = _planter.Value - _tree;
        _offset.y = 0f;
        return _offset.magnitude < MIN_SIDE ? Vector3.back : _offset.normalized;
    }

    /// <summary>쓰러지는 쪽(길이 1, 수평): 카메라에서 볼 때 오른쪽.</summary>
    public static Vector3 FallDirection(Vector3 _side)
    {
        return Vector3.Cross(Vector3.up, -_side);
    }

    /// <summary>_direction 쪽으로 _degrees만큼 기운 회전.</summary>
    public static Quaternion Tilt(Vector3 _direction, float _degrees)
    {
        return Quaternion.AngleAxis(_degrees, Vector3.Cross(Vector3.up, _direction));
    }

    /// <summary>줄기가 꺾이는 자리(나무 가운데 땅 기준).</summary>
    public static Vector3 Hinge(Vector3 _direction, WorldTreeSettings _settings)
    {
        return _direction * _settings.HingeDistance + Vector3.up * _settings.CutHeight;
    }

    /// <summary>카메라 자리. _progress(0~1) 동안 가까이에서 천천히 뒤로 빠진다.</summary>
    public static Vector3 CameraPosition(Vector3 _tree, Vector3 _side, float _progress, WorldTreeSettings _settings)
    {
        float _distance = Mathf.Lerp(_settings.CameraStartDistance, _settings.CameraEndDistance, Mathf.SmoothStep(0f, 1f, _progress));
        return _tree + _side * _distance + Vector3.up * _settings.CameraHeight;
    }

    /// <summary>카메라가 보는 곳. _fall(쓰러진 정도 0~1)을 따라 오른쪽 아래로 내려간다.</summary>
    public static Vector3 CameraLook(Vector3 _tree, Vector3 _side, float _fall, WorldTreeSettings _settings)
    {
        float _height = Mathf.Lerp(_settings.LookHeight, _settings.LookFallenHeight, _fall);
        return _tree + FallDirection(_side) * (_settings.LookFallenSide * _fall) + Vector3.up * _height;
    }
}
