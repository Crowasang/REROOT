using UnityEngine;

// 마우스 이동량 보정(순수 계산). Pointer.delta는 한 프레임 안에서 값이 누적되어 오므로(두 번째 값 = 첫 값 + 새 이동량)
// 그대로 더하면 마우스 폴링 속도와 fps에 따라 감도가 달라진다. 프레임이 바뀌면 0부터 다시 쌓이는 것으로 보고 늘어난 만큼만 꺼낸다.
public sealed class LookDeltaFilter
{
    private int _lastFrame = -1;
    private Vector2 _lastValue;

    /// <summary>이번 입력에서 새로 늘어난 이동량을 돌려준다.</summary>
    public Vector2 Increment(int _frame, Vector2 _value)
    {
        if (_frame != _lastFrame)
        {
            _lastFrame = _frame;
            _lastValue = Vector2.zero;
        }

        Vector2 _increment = _value - _lastValue;
        _lastValue = _value;
        return _increment;
    }

    /// <summary>기억한 프레임과 값을 지운다(다시 바인딩할 때).</summary>
    public void Reset()
    {
        _lastFrame = -1;
        _lastValue = Vector2.zero;
    }
}
