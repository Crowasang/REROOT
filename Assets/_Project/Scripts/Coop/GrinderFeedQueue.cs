using System.Collections.Generic;

// 분쇄기에 던져 넣어 날아가는 중인 목재(순수 계산). 도착 시각(서버 시간)이 되어야 투입구에 들어간다.
// 날아가는 양(Pending)은 투입구 빈자리 계산에서 미리 빼 둔다(도착했을 때 넘치지 않게).
public sealed class GrinderFeedQueue
{
    private readonly List<(int amount, double landAt)> _inFlight = new();

    public int Pending { get; private set; }

    public void Enqueue(int _amount, double _landAt)
    {
        if (_amount <= 0)
        {
            return;
        }

        _inFlight.Add((_amount, _landAt));
        Pending += _amount;
    }

    /// <summary>_now까지 도착한 양을 꺼내 돌려준다.</summary>
    public int TakeLanded(double _now)
    {
        int _landed = 0;
        for (int i = _inFlight.Count - 1; i >= 0; i--)
        {
            if (_inFlight[i].landAt <= _now)
            {
                _landed += _inFlight[i].amount;
                _inFlight.RemoveAt(i);
            }
        }

        Pending -= _landed;
        return _landed;
    }

    public void Clear()
    {
        _inFlight.Clear();
        Pending = 0;
    }
}
