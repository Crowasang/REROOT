using UnityEngine;

// 참가자가 보낸 눈 위치가 서버가 아는 몸 근처인지 보는 규칙(순수). 서버의 몸은 전송·보간 때문에 조금 뒤처지므로
// 빨리 달릴수록 그만큼(이동 속도 × 늦는 시간) 더 떨어져 있어도 받아 준다.
public static class EyeCheck
{
    /// <summary>눈이 몸에서 허용 거리 안이면 true.</summary>
    public static bool IsNearBody(Vector3 _eyePosition, Vector3 _bodyPosition, float _maxDistance, float _moveSpeed, float _lagSeconds)
    {
        float _allowed = _maxDistance + Mathf.Max(0f, _moveSpeed) * _lagSeconds;
        return (_eyePosition - _bodyPosition).sqrMagnitude <= _allowed * _allowed;
    }
}
