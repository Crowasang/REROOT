using UnityEngine;

// 1인칭 이동 속도 계산(순수 계산). 입력의 위쪽(W)이 바라보는 방향이다.
public static class FirstPersonMove
{
    /// <summary>입력을 yaw만큼 돌린 수평 속도. 입력 길이는 1을 넘지 않게 잘라 대각선도 같은 빠르기다.</summary>
    public static Vector3 Velocity(Vector2 _input, float _yawDegrees, float _speed)
    {
        Vector2 _clamped = Vector2.ClampMagnitude(_input, 1f);
        return Quaternion.Euler(0f, _yawDegrees, 0f) * new Vector3(_clamped.x, 0f, _clamped.y) * _speed;
    }
}
