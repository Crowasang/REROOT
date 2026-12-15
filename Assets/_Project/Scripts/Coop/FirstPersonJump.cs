using UnityEngine;

// 1인칭 점프 계산(순수). 공중에서는 중력을 줄여 붕 뜨게 하고, 착지 직전에 누르거나 발을 뗀 직후에 눌러도 뛴다.
public static class FirstPersonJump
{
    /// <summary>줄어든 중력(_gravity × _gravityScale)으로 올라가 정확히 _height에서 멈추는 처음 위 속도.</summary>
    public static float LaunchSpeed(float _height, float _gravity, float _gravityScale)
    {
        if (_height <= 0f)
        {
            return 0f;
        }

        return Mathf.Sqrt(2f * Mathf.Abs(_gravity) * Mathf.Clamp01(_gravityScale) * _height);
    }

    /// <summary>공중에서 중력을 _gravityScale배로 줄이려고 더하는 가속도(중력 반대 방향).</summary>
    public static Vector3 AirLift(Vector3 _gravity, float _gravityScale)
    {
        return -_gravity * (1f - Mathf.Clamp01(_gravityScale));
    }

    /// <summary>누른 지 _bufferSeconds 안이고 땅을 떠난 지 _coyoteSeconds 안이면 뛴다.</summary>
    public static bool CanJump(float _sincePressed, float _sinceGrounded, float _bufferSeconds, float _coyoteSeconds)
    {
        return _sincePressed <= _bufferSeconds && _sinceGrounded <= _coyoteSeconds;
    }
}
