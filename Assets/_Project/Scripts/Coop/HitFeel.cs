using UnityEngine;

/// <summary>내 타격의 손맛 계산(순수).</summary>
public static class HitFeel
{
    /// <summary>팔이 멈추는 시간(초). 공격이 빠르면 휘두르기 시간의 _maxRatio까지만 멈춘다.</summary>
    public static float StopSeconds(float _seconds, float _maxRatio, float _attacksPerSecond)
    {
        return Mathf.Min(_seconds, _maxRatio / Mathf.Max(0.1f, _attacksPerSecond));
    }
}
