using UnityEngine;

// 협동 플레이어 애니 계산(순수). 네트워크로 옮겨지는 다른 사람도 같은 식으로 그리도록 위치 변화에서 빠르기를 구한다.
public static class PlayerAnimationMath
{
    /// <summary>빠르기(m/s)를 이동 속도로 나눈 0~1 비율(대기 ↔ 달리기 섞기 값).</summary>
    public static float SpeedRatio(float _speed, float _moveSpeed)
    {
        if (_moveSpeed <= 0f)
        {
            return 0f;
        }

        return Mathf.Clamp01(_speed / _moveSpeed);
    }

    /// <summary>
    /// 이번 프레임 수평 이동량으로 빠르기(m/s)를 부드럽게 따라간다.
    /// 다른 사람 위치는 네트워크로 몰려 와 프레임마다 0과 두 배를 오가므로, 자르기 전에 빠르기 자체를 부드럽게 한다.
    /// </summary>
    public static float SmoothedSpeed(float _current, Vector3 _delta, float _deltaTime, float _smoothTime)
    {
        if (_deltaTime <= 0f)
        {
            return _current;
        }

        _delta.y = 0f;
        float _raw = _delta.magnitude / _deltaTime;
        if (_smoothTime <= 0f)
        {
            return _raw;
        }

        float _blend = 1f - Mathf.Exp(-_deltaTime / _smoothTime);
        return Mathf.Lerp(_current, _raw, _blend);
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
