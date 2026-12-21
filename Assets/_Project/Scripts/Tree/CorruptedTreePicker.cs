using System.Collections.Generic;

// 숲 가운데서 멀수록 더 오염된 나무를 고른다(순수). 경계는 나무마다 조금씩 어긋나게 해 두 종류가 섞이며 바뀐다.
public static class CorruptedTreePicker
{
    /// <summary>
    /// 이 거리의 오염 단계(0 = 오염되지 않은 나무, 1부터 _startDistances 순서). _startDistances는 가까운 것부터.
    /// _blend: 경계 앞뒤로 섞이는 거리(m). _roll: 나무마다 정해진 0~1 값.
    /// </summary>
    public static int Pick(float _distance, IReadOnlyList<float> _startDistances, float _blend, float _roll)
    {
        float _shifted = _distance + (_roll * 2f - 1f) * _blend;
        int _stage = 0;
        while (_stage < _startDistances.Count && _shifted >= _startDistances[_stage])
        {
            _stage++;
        }

        return _stage;
    }
}
