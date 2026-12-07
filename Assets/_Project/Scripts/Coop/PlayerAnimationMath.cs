using UnityEngine;

// 협동 플레이어 애니 계산(순수). 네트워크로 옮겨지는 다른 사람도 같은 식으로 그리도록 위치 변화에서 빠르기를 구한다.
public static class PlayerAnimationMath
{
    /// <summary>이번 프레임 수평 이동량을 이동 속도로 나눈 0~1 비율(대기 ↔ 달리기 섞기 값).</summary>
    public static float NormalizedSpeed(Vector3 _delta, float _deltaTime, float _moveSpeed)
    {
        if (_deltaTime <= 0f || _moveSpeed <= 0f)
        {
            return 0f;
        }

        _delta.y = 0f;
        return Mathf.Clamp01(_delta.magnitude / _deltaTime / _moveSpeed);
    }

    /// <summary>베기 클립이 휘두르기 한 번(1 / 공격 속도) 안에 끝나도록 하는 재생 속도. 공격 속도를 아직 모르면 1.</summary>
    public static float ChopPlaybackSpeed(float _clipLength, float _attacksPerSecond)
    {
        if (_attacksPerSecond <= 0f || _clipLength <= 0f)
        {
            return 1f;
        }

        return _clipLength * _attacksPerSecond;
    }
}
