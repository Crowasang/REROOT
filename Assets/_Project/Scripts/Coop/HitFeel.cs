using UnityEngine;

/// <summary>내 타격의 손맛 계산(순수). 많이 쓰러뜨릴수록 세지만 상한을 넘지 않는다.</summary>
public static class HitFeel
{
    /// <summary>화면이 튕기는 각도(도). 쓰러진 나무가 두 배가 될 때마다 절반씩 더 세진다.</summary>
    public static float KickDegrees(int _felled, float _hitDegrees, float _fellDegrees, float _maxDegrees)
    {
        if (_felled <= 0)
        {
            return Mathf.Min(_hitDegrees, _maxDegrees);
        }

        return Mathf.Min(_fellDegrees * (1f + 0.5f * Mathf.Log(_felled, 2f)), _maxDegrees);
    }

    /// <summary>팔이 멈추는 시간(초). 공격이 빠르면 휘두르기 시간의 _maxRatio까지만 멈춘다.</summary>
    public static float StopSeconds(float _seconds, float _maxRatio, float _attacksPerSecond)
    {
        return Mathf.Min(_seconds, _maxRatio / Mathf.Max(0.1f, _attacksPerSecond));
    }
}
