using UnityEngine;

// 1인칭 시점 각도 계산(순수 계산). x = yaw(좌우, 도), y = pitch(위아래, 도, 음수가 위).
public static class LookAngles
{
    /// <summary>마우스 이동량을 시점 각도에 더한다. yaw는 0 이상 360 미만으로 감고, 마우스 위쪽(+y)은 위를 보도록(_isInverted면 아래를) pitch를 바꿔 범위로 자른다.</summary>
    public static Vector2 Apply(Vector2 _yawPitch, Vector2 _mouseDelta, float _sensitivity, float _minPitch, float _maxPitch, bool _isInverted = false)
    {
        float _yaw = Mathf.Repeat(_yawPitch.x + _mouseDelta.x * _sensitivity, 360f);
        float _pitch = Mathf.Clamp(_yawPitch.y - (_isInverted ? -_mouseDelta.y : _mouseDelta.y) * _sensitivity, _minPitch, _maxPitch);
        return new Vector2(_yaw, _pitch);
    }
}
