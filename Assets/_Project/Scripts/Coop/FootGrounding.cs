using UnityEngine;

// 디딘 발이 땅에 닿게 몸을 올리고 내리는 계산(순수). 사람 뼈대용 걷기 동작을 다리가 짧은 치비에 옮기면 발이 뜨거나 묻힌다.
public static class FootGrounding
{
    /// <summary>몸을 옮길 새 높이. _lowestSoleY는 지금 높이(_currentOffset)에서 잰 가장 낮은 발바닥, _groundY는 플레이어 발밑. _maxCorrection을 넘게는 안 옮긴다.</summary>
    public static float Offset(float _currentOffset, float _lowestSoleY, float _groundY, float _restOffset, float _maxCorrection)
    {
        float _offset = _currentOffset + _groundY - _lowestSoleY;
        return Mathf.Clamp(_offset, _restOffset - _maxCorrection, _restOffset + _maxCorrection);
    }
}
