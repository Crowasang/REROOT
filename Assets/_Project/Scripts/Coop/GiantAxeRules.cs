using UnityEngine;

// 길을 여는 도끼(우클릭)를 쓸 수 있는지와 내리찍는 동작 계산(순수).
public static class GiantAxeRules
{
    /// <summary>정화의 물결과 같은 때에, 가방에 자리가 있을 때만 쓴다(벤 목재가 가방으로 간다). 못 쓰면 쿨타임도 돌지 않는다.</summary>
    public static bool CanCast(bool _unlocked, bool _ready, CoopRunState _state, bool _inPlainZone, bool _bagFull)
    {
        return CleansingWaveRules.CanCast(_unlocked, _ready, _state, _inPlainZone) && !_bagFull;
    }

    /// <summary>길이 길수록 도끼도 커지되 정한 크기를 넘지 않는다(m).</summary>
    public static float AxeLength(float _laneLength, float _share, float _min, float _max)
    {
        return Mathf.Clamp(_laneLength * _share, _min, _max);
    }

    /// <summary>자루 각도(도, 0 = 앞으로 누워 땅에 박힘). 솟은 뒤 살짝 뒤로 젖혔다가 점점 빠르게 내리찍고 멈춘다.</summary>
    public static float Pitch(float _time, float _raiseSeconds, float _slamSeconds, float _topDegrees, float _backDegrees)
    {
        if (_time < _raiseSeconds)
        {
            return _topDegrees + _backDegrees * Mathf.SmoothStep(0f, 1f, _time / _raiseSeconds);
        }

        float _fall = Mathf.Clamp01((_time - _raiseSeconds) / _slamSeconds);
        return (_topDegrees + _backDegrees) * (1f - _fall * _fall);
    }

    /// <summary>멀수록 약해지는 화면 흔들림(도).</summary>
    public static float Shake(float _degrees, float _distance, float _range)
    {
        return _degrees * Mathf.Clamp01(1f - _distance / _range);
    }
}
